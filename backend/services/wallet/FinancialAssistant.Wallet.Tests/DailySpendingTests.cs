using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;
using FinancialAssistant.Wallet.Infrastructure;
using Xunit;

namespace FinancialAssistant.Wallet.Tests;

public sealed class DailySpendingTests
{
    private static readonly DateOnly Today = new(2026, 1, 3);
    private static readonly WalletTotals Totals = new("UAH", 500m, 0m);

    private static PurchaseDay Day(int ago, string amount) => new(Today.AddDays(-ago), amount);

    private static PurchaseTotal History(params PurchaseDay[] days) =>
        new(Guid.NewGuid(), "UAH", "200.00", new PurchaseWindow(Today, true, days));

    private static DailySpending? Calculate(params PurchaseTotal[] purchases) =>
        DailySpending.Calculate(Today, Totals, purchases, 0m, 0m);

    [Fact]
    public void UsesSevenCompleteDaysFloorsCentsAndSubtractsTodayOnce()
    {
        var result = Calculate(
            History(Day(7, "10.00"), Day(2, "20.00"), Day(1, "30.06"), Day(0, "2.20")),
            History(Day(1, "10.00"), Day(0, "0.55")),
            History(Day(0, "100.00")) with { Currency = "USD" });
        Assert.NotNull(result);
        Assert.True(result.CoversWeek);
        Assert.Equal(3, result.ActiveDays);
        Assert.Equal(70.06m, result.Week);
        Assert.Equal(10m, result.Average);
        Assert.Equal(2.75m, result.SpentToday);
        Assert.Equal(7.25m, result.Remaining);
    }

    [Fact]
    public void SparseOrShortHistoryIsNotAZeroAllowance()
    {
        Assert.Null(Calculate()!.Remaining);
        Assert.Null(Calculate(History(Day(2, "4.00")), History(Day(2, "2.00"), Day(1, "3.00")))!.Average);
        var recent = new PurchaseWindow(Today, false, [Day(1, "2.00"), Day(4, "3.00"), Day(5, "4.00")]);
        var shortHistory = Calculate(History() with { Window = recent }, History() with { Currency = "USD" });
        Assert.NotNull(shortHistory);
        Assert.False(shortHistory.CoversWeek);
        Assert.Null(shortHistory.Remaining);
        Assert.Equal(0m, Calculate(History(Day(7, "7.00"), Day(2, "7.00"), Day(1, "7.00"), Day(0, "4.00")))!.Remaining);
    }

    [Fact]
    public void CapsByNetFundsLessSavedAndOutstandingBorrowingNotPrincipalOrUnusedCredit()
    {
        var history = History(Day(7, "70.00"), Day(6, "50.00"), Day(1, "70.00"), Day(0, "5.00"));
        var wallets = new PersonalWallets("owner");
        wallets.Add(new PersonalWallet(history.WalletId, "owner", "Cash", WalletKind.Cash, "UAH", 300m));
        wallets.Add(new PersonalWallet(Guid.NewGuid(), "owner", "Card", WalletKind.CreditCard, "UAH", -20m, 900m));
        var goal = new SavingsGoal(Guid.NewGuid(), history.WalletId, "Reserve", "UAH", 50m);
        var loan = new PersonalLoan(Guid.NewGuid(), "borrow", "Peer", "UAH", 100m, 22m);
        var balances = new WalletBalances(wallets, PurchaseBalances.Apply(wallets, [history])) { Purchases = [history] };
        var summary = WalletOverview.Create(balances,
            [loan, loan with { Currency = "EUR" }, loan with { Direction = "lend" }], [goal], Today);
        var daily = summary.Daily["UAH"]!;
        Assert.Equal(80m, summary.Wallets.Totals().Single().NetBalance);
        Assert.Equal(50m, daily.Saved);
        Assert.Equal(22m, daily.Borrowed);
        Assert.Equal(8m, daily.Available);
        Assert.Equal(8m, daily.Remaining);
        var reserved = WalletOverview.Create(balances, [loan], [goal with { Target = 1000m }], Today);
        Assert.Equal(100m, reserved.Daily["UAH"]!.Saved);
        Assert.Equal(0m, reserved.Daily["UAH"]!.Remaining);
    }

    [Fact]
    public void PendingAndOverdueBillsReduceOnlyTheMatchingReferenceUntilReleased()
    {
        var history = History(Day(7, "70.00"), Day(6, "50.00"), Day(1, "70.00"), Day(0, "5.00"));
        var wallets = new PersonalWallets("owner");
        wallets.Add(new PersonalWallet(history.WalletId, "owner", "Cash", WalletKind.Cash, "UAH", 300m));
        var balances = new WalletBalances(wallets, PurchaseBalances.Apply(wallets, [history])) { Purchases = [history] };
        var pending = new PlannedBill(Guid.NewGuid(), "Rent", "UAH", 90m, Today.AddDays(5));
        var overdue = new PlannedBill(Guid.NewGuid(), "Water", "UAH", 7.01m, Today.AddDays(-1));
        var result = WalletOverview.Create(balances, [], [], Today, pending, overdue,
            pending with { Id = Guid.NewGuid(), Currency = "USD" });
        var daily = result.Daily["UAH"]!;
        Assert.Equal(100m, result.Wallets.Totals().Single().NetBalance);
        Assert.Equal(97.01m, daily.Committed);
        Assert.Equal(2.99m, daily.Remaining);
        Assert.Equal(5m, daily.SpentToday);
        Assert.Equal(10m, WalletOverview.Create(balances, [], [], Today, pending).Daily["UAH"]!.Remaining);
        Assert.Equal(0m, WalletOverview.Create(balances, [], [], Today, pending with { Amount = 101m }).Daily["UAH"]!.Available);
    }

    [Fact]
    public void BillRecordRejectsInvalidOrCorruptData()
    {
        var bill = new PlannedBill(Guid.NewGuid(), "Rent", "UAH", 0.01m, Today);
        var record = new DurableRecord(0, OwnedRecordCodec.Encode(1, bill));
        Assert.Equal(bill, PostgresWalletStore.DecodeBill(record));
        Assert.Throws<StorageUnavailableException>(() => PostgresWalletStore.DecodeBill(record with { Revision = 1 }));
        foreach (var invalid in new[] { bill with { Amount = 0 }, bill with { Amount = 0.001m },
            bill with { Name = " " }, bill with { Name = "a\nb" }, bill with { Id = Guid.Empty },
            bill with { Currency = "BTC" }, bill with { Due = default } })
        {
            Assert.Throws<ArgumentException>(invalid.Validate);
            Assert.Throws<StorageUnavailableException>(() =>
                PostgresWalletStore.DecodeBill(new DurableRecord(0, OwnedRecordCodec.Encode(1, invalid))));
        }
    }

    [Fact]
    public void MissingOrStaleWindowCannotProducePartialAdvice()
    {
        var ready = History(Day(7, "14.00"), Day(6, "4.00"), Day(1, "3.00"));
        Assert.Null(Calculate(ready, History() with { Window = null }));
        Assert.Null(Calculate(ready, History() with { Window = new PurchaseWindow(Today.AddDays(-1), true, []) }));
    }

    [Fact]
    public void RejectsInvalidDaysAndInconsistentTotals()
    {
        Assert.Throws<StorageUnavailableException>(() => Calculate(History(Day(-1, "1.00"))));
        Assert.Throws<StorageUnavailableException>(() => Calculate(History(Day(8, "1.00"))));
        Assert.Throws<StorageUnavailableException>(() => Calculate(History(Day(0, "1.00"), Day(0, "2.00"))));
        Assert.Throws<StorageUnavailableException>(() => Calculate(History(Day(1, "1.2"))));
        Assert.Throws<StorageUnavailableException>(() => Calculate(History(Day(1, "100.01"), Day(2, "100.00"))));
    }
}
