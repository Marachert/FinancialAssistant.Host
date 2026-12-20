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

    private static PersonalWallet Create(WalletKind kind, decimal balance, decimal? limit = null, string currency = "UAH") =>
        new(Guid.NewGuid(), Owner, "Test wallet", kind, currency, balance, limit);
}
