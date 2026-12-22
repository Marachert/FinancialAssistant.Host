using FinancialAssistant.Wallet.Domain;
using Xunit;

namespace FinancialAssistant.Wallet.Tests;

public sealed class PersonalWalletTests
{
    private const string Owner = "test-owner";

    [Fact]
    public void TotalsReconcileSignedBalancesWithoutCreditOrCurrencyDoubleCounting()
    {
        var wallets = new PersonalWallets(Owner);
        wallets.Add(Create(WalletKind.Cash, 1200.01m));
        wallets.Add(Create(WalletKind.DebitCard, 2300.02m, currency: " uah "));
        wallets.Add(Create(WalletKind.CreditCard, -500.05m, 10000m));
        wallets.Add(Create(WalletKind.CreditCard, 18.90m, 6000m));
        wallets.Add(Create(WalletKind.CreditCard, -50.14m, currency: "USD"));

        var totals = wallets.Totals();
        Assert.Equal(2, totals.Count);
        Assert.Equal(new WalletTotals("UAH", 3518.93m, 500.05m), totals[0]);
        Assert.Equal(3018.88m, totals[0].NetBalance);
        Assert.Equal(new WalletTotals("USD", 0m, 50.14m), totals[1]);
        Assert.Equal(-50.14m, totals[1].NetBalance);
        foreach (var total in totals)
        {
            Assert.Equal(wallets.Items.Where(item => item.Currency == total.Currency)
                .Sum(item => item.Balance), total.NetBalance);
        }
    }

    [Theory]
    [InlineData(50, 50, 0, 100)]
    [InlineData(0, 0, 0, 100)]
    [InlineData(-40, 0, 40, 60)]
    [InlineData(-100, 0, 100, 0)]
    [InlineData(-115, 0, 115, 0)]
    public void RemainingCreditNeverChangesOwnFundsOrCapsDebt(int balance, int funds, int debt, int unused)
    {
        var card = Create(WalletKind.CreditCard, balance, 100m);
        Assert.Equal(funds, card.OwnFunds);
        Assert.Equal(debt, card.CreditDebt);
        Assert.Equal((decimal?)unused, card.UnusedCredit);
    }

    [Theory]
    [InlineData(WalletKind.Cash, 100, 100, null, "own", 0)]
    [InlineData(WalletKind.DebitCard, 20, 25, null, "insufficient", 0)]
    [InlineData(WalletKind.CreditCard, 25, 20, null, "own", 0)]
    [InlineData(WalletKind.CreditCard, 25, 35, 10, "credit", 10)]
    [InlineData(WalletKind.CreditCard, -25, 5, 29, "overLimit", 5)]
    [InlineData(WalletKind.CreditCard, -25, 5, null, "unknownLimit", 5)]
    public void PreviewSeparatesNewDebtAndLeavesBalancesUntouched(WalletKind kind, int balance, int amount,
        int? limit, string state, int additional)
    {
        var wallet = Create(kind, balance, limit);
        var preview = wallet.PreviewExpense(amount, "UAH");
        Assert.Equal(new ExpenseProjection(balance - amount, additional, state), preview);
        Assert.Equal(balance, wallet.Balance);
    }

    [Fact]
    public void PreviewPreservesCentsAndRejectsInvalidAmountsAndUnpricedCurrencies()
    {
        var wallet = Create(WalletKind.CreditCard, 0.10m, 0.02m);
        Assert.Equal(new ExpenseProjection(-0.01m, 0.01m, "credit"), wallet.PreviewExpense(0.11m, "UAH"));
        Assert.Throws<ArgumentException>(() => wallet.PreviewExpense(1m, "EUR"));
        foreach (var amount in new[] { 0m, -1m, 0.001m, decimal.MaxValue })
        {
            Assert.Throws<ArgumentException>(() => wallet.PreviewExpense(amount, "UAH"));
        }

        var maxDebt = Create(WalletKind.CreditCard, -999_999_999_999.99m);
        Assert.Throws<ArgumentException>(() => maxDebt.PreviewExpense(0.01m, "UAH"));
    }

    [Fact]
    public void MissingLimitIsNotAZeroLimit()
    {
        var card = Create(WalletKind.CreditCard, -25.50m);
        Assert.Null(card.UnusedCredit);
        Assert.Equal(25.50m, card.CreditDebt);
        Assert.Equal(0m, Create(WalletKind.CreditCard, 0m, 0m).UnusedCredit);
    }

    [Fact]
    public void FirstWalletIsDefaultAndAnExplicitOverrideDoesNotChangeIt()
    {
        var wallets = new PersonalWallets(Owner);
        Assert.Empty(wallets.Totals());
        Assert.Null(wallets.DefaultWalletId);
        Assert.Throws<InvalidOperationException>(() => wallets.Resolve());
        var cash = Create(WalletKind.Cash, 10m);
        var debit = Create(WalletKind.DebitCard, 20m);
        wallets.Add(cash);
        wallets.Add(debit);
        Assert.Same(debit, wallets.Resolve(debit.Id));
        Assert.Same(cash, wallets.Resolve());
        wallets.SetDefault(debit.Id);
        Assert.Same(cash, wallets.Resolve(cash.Id));
        Assert.Same(debit, wallets.Resolve());
    }

    [Fact]
    public void DuplicateOrForeignWalletCannotChangeTotalsOrSilentlyFallBack()
    {
        var wallets = new PersonalWallets(Owner);
        var own = Create(WalletKind.Cash, 15m);
        wallets.Add(own);
        var foreign = new PersonalWallet(Guid.NewGuid(), Owner.ToUpperInvariant(), "Other", WalletKind.Cash, "UAH", 11m);
        Assert.Throws<ArgumentException>(() => wallets.Add(own));
        Assert.Throws<ArgumentException>(() => wallets.Add(foreign));
        Assert.Throws<InvalidOperationException>(() => wallets.Resolve(foreign.Id));
        Assert.Throws<InvalidOperationException>(() => wallets.SetDefault(foreign.Id));
        Assert.Same(own, wallets.Resolve());
        Assert.Equal(15m, Assert.Single(wallets.Totals()).NetBalance);
    }

    [Theory]
    [InlineData(WalletKind.Cash)]
    [InlineData(WalletKind.DebitCard)]
    public void NonCreditWalletCannotBorrow(WalletKind kind)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(kind, -0.01m));
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(kind, 0m, 1m));
    }

    [Fact]
    public void RejectsInvalidMoneyBeforeCalculation()
    {
        const decimal max = 999_999_999_999.99m;
        Assert.Equal(max, Create(WalletKind.Cash, max).Balance);
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(WalletKind.Cash, max + 0.01m));
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(WalletKind.CreditCard, decimal.MinValue));
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(WalletKind.DebitCard, 0.001m));
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(WalletKind.CreditCard, 0m, 1.001m));
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(WalletKind.CreditCard, 0m, -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => Create((WalletKind)0, 0m));
        Assert.Throws<ArgumentException>(() => Create(WalletKind.Cash, 0m, currency: "XYZ"));
    }

    [Theory]
    [InlineData(-35, 10, -25, 10)]
    [InlineData(-35, 35, 0, 35)]
    [InlineData(-35, 40, 5, 35)]
    [InlineData(10, 20, 30, 0)]
    public void IncomePreviewReducesDebtWithoutChangingTheWallet(int before, int amount, int after, int repaid)
    {
        var wallet = Create(WalletKind.CreditCard, before, 50m);
        Assert.Equal(new IncomeProjection(after, repaid), wallet.PreviewIncome(amount, "UAH"));
        Assert.Equal(before, wallet.Balance);
    }

    [Fact]
    public void IncomePreviewRequiresPositiveExactMoneyInTheWalletCurrency()
    {
        var wallet = Create(WalletKind.Cash, 0.01m);
        Assert.Equal(new IncomeProjection(0.02m, 0m), wallet.PreviewIncome(0.01m, "UAH"));
        foreach (var amount in new[] { 0m, -1m, 0.001m, 999_999_999_999.99m })
        {
            Assert.Throws<ArgumentException>(() => wallet.PreviewIncome(amount, "UAH"));
        }
        Assert.Throws<ArgumentException>(() => wallet.PreviewIncome(1m, "EUR"));
    }

    [Fact]
    public void TransferPreviewPreservesNetFundsAndReportsBothDebtChanges()
    {
        var wallets = new PersonalWallets(Owner);
        var card = Create(WalletKind.CreditCard, -10m, 50m);
        var source = Create(WalletKind.CreditCard, 5m, 100m);
        wallets.Add(card);
        wallets.Add(source);
        var preview = wallets.PreviewTransfer(source.Id, card.Id, 12.25m, "UAH");
        Assert.Equal(new ExpenseProjection(-7.25m, 7.25m, "credit"), preview.Source);
        Assert.Equal(new IncomeProjection(2.25m, 10m), preview.Destination);
        Assert.Equal(Assert.Single(wallets.Totals()).NetBalance,
            preview.Source.BalanceAfter + preview.Destination.BalanceAfter);
        Assert.Equal(card, wallets.Resolve());
        Assert.Equal(source, wallets.Resolve(source.Id));
    }

    [Fact]
    public void TransferPreviewChecksBothWalletsAndNeverUsesAnImplicitExchangeRate()
    {
        var wallets = new PersonalWallets(Owner);
        var cash = Create(WalletKind.Cash, 1m);
        var debit = Create(WalletKind.DebitCard, 0m);
        var euro = Create(WalletKind.Cash, 0m, currency: "EUR");
        wallets.Add(cash);
        wallets.Add(debit);
        wallets.Add(euro);
        Assert.Equal("insufficient", wallets.PreviewTransfer(cash.Id, debit.Id, 1.01m, "UAH").Source.State);
        Assert.Throws<ArgumentException>(() => wallets.PreviewTransfer(cash.Id, cash.Id, 1m, "UAH"));
        Assert.Throws<ArgumentException>(() => wallets.PreviewTransfer(cash.Id, euro.Id, 1m, "UAH"));
        Assert.Throws<ArgumentException>(() => wallets.PreviewTransfer(cash.Id, debit.Id, 0.001m, "UAH"));
        Assert.Throws<InvalidOperationException>(() => wallets.PreviewTransfer(cash.Id, Guid.NewGuid(), 1m, "UAH"));
    }

    private static PersonalWallet Create(WalletKind kind, decimal balance, decimal? limit = null, string currency = "UAH") =>
        new(Guid.NewGuid(), Owner, "Test wallet", kind, currency, balance, limit);
}
