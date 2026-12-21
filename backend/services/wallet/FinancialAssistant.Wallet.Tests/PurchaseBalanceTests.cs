using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;
using FinancialAssistant.Wallet.Infrastructure;
using Xunit;

namespace FinancialAssistant.Wallet.Tests;

public sealed class PurchaseBalanceTests
{
    [Fact]
    public void OpeningFundsAreNeverMutatedAndDebtIsCountedOnce()
    {
        var openings = new PersonalWallets("owner");
        var cash = Guid.NewGuid();
        var card = Guid.NewGuid();
        openings.Add(new PersonalWallet(cash, "owner", "Cash", WalletKind.Cash, "UAH", 100m));
        openings.Add(new PersonalWallet(card, "owner", "Card", WalletKind.CreditCard, "UAH", 10m, 50m));
        openings.Add(new PersonalWallet(Guid.NewGuid(), "owner", "Debit", WalletKind.DebitCard, "EUR", 5m));
        openings.SetDefault(card);
        PurchaseTotal[] totals = [new(cash, "UAH", "12.30"), new(card, "UAH", "45.01")];
        var book = PurchaseBalances.Apply(openings, totals);
        Assert.Equal(10m, openings.Resolve().Balance);
        Assert.Equal(-35.01m, book.Resolve().Balance);
        Assert.Equal(14.99m, book.Resolve().UnusedCredit);
        Assert.Equal(-40.01m, book.Resolve().PreviewExpense(5m, "UAH").BalanceAfter);
        Assert.Equal(new WalletTotals("UAH", 87.70m, 35.01m), book.Totals().Single(t => t.Currency == "UAH"));
        Assert.Equal(5m, book.Totals().Single(t => t.Currency == "EUR").NetBalance);
        Assert.Equal(book.Totals(), PurchaseBalances.Apply(openings, totals).Totals());
    }

    [Fact]
    public void IncomePaysOffDebtBeforeAddingSpendableCashWithoutMutatingOpenings()
    {
        var openings = new PersonalWallets("owner");
        var card = Guid.NewGuid();
        var cash = Guid.NewGuid();
        openings.Add(new PersonalWallet(card, "owner", "Card", WalletKind.CreditCard, "UAH", -35.01m, 50m));
        openings.Add(new PersonalWallet(cash, "owner", "Cash", WalletKind.Cash, "UAH", 0m));
        var salary = new PurchaseTotal(card, "UAH", "40.00");
        var funded = PurchaseBalances.AddIncome(openings, [salary, new(cash, "UAH", "10.00")]);
        var book = PurchaseBalances.Apply(funded, [new(cash, "UAH", "10.00")]);
        Assert.Equal(-35.01m, openings.Resolve().Balance);
        Assert.Equal(4.99m, book.Resolve().Balance);
        Assert.Equal(new WalletTotals("UAH", 4.99m, 0m), Assert.Single(book.Totals()));
        Assert.Throws<StorageUnavailableException>(() => PurchaseBalances.AddIncome(openings, [salary, salary]));
        Assert.Throws<StorageUnavailableException>(() => PurchaseBalances.AddIncome(openings, [salary with { Currency = "USD" }]));
    }

    [Fact]
    public void InconsistentTotalsCannotSilentlyRestoreAnOpeningBalance()
    {
        var openings = new PersonalWallets("owner");
        var id = Guid.NewGuid();
        openings.Add(new PersonalWallet(id, "owner", "Cash", WalletKind.Cash, "UAH", 10m));
        var total = new PurchaseTotal(id, "UAH", "1.00");
        Assert.Throws<StorageUnavailableException>(() => PurchaseBalances.Apply(openings, [total, total]));
        Assert.Throws<StorageUnavailableException>(() => PurchaseBalances.Apply(openings, [total with { Currency = "USD" }]));
        Assert.Throws<StorageUnavailableException>(() => PurchaseBalances.Apply(openings, [total with { WalletId = Guid.NewGuid() }]));
        foreach (var amount in new[] { "-1.00", "10.01", "0.00", "1e2", "1.001", "1,25" })
        {
            Assert.Throws<StorageUnavailableException>(() => PurchaseBalances.Apply(openings, [total with { Amount = amount }]));
        }
    }
}
