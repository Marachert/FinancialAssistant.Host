using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;
using FinancialAssistant.Wallet.Infrastructure;
using Xunit;

namespace FinancialAssistant.Wallet.Tests;

public sealed class SavingsGoalTests
{
    private readonly Guid cash = Guid.NewGuid();
    private readonly Guid debit = Guid.NewGuid();

    private PersonalWallets Book()
    {
        var wallets = new PersonalWallets("owner");
        wallets.Add(new PersonalWallet(cash, "owner", "Cash", WalletKind.Cash, "UAH", 99.99m));
        wallets.Add(new PersonalWallet(debit, "owner", "Debit", WalletKind.DebitCard, "UAH", 0m));
        return wallets;
    }

    [Fact]
    public void FollowsBothTransferLegsAndNeverChangesNetBalance()
    {
        var position = new WalletPosition(Book());
        var first = new SavingsGoal(Guid.NewGuid(), cash, "First", "UAH", 100m);
        var second = new SavingsGoal(Guid.NewGuid(), debit, "Second", "UAH", 20m);
        var before = position.Funded([]);
        Assert.Equal(new SavingsProgress(first, 99.99m, 0.01m, 99), first.Project(before));
        Assert.Equal(new SavingsProgress(second, 0m, 20m, 0), second.Project(before));

        position.Include(new TransferOrder(Guid.NewGuid(), cash, debit, 25m, "UAH"));
        var after = position.Funded([]);
        Assert.Equal(new SavingsProgress(first, 74.99m, 25.01m, 74), first.Project(after));
        Assert.Equal(new SavingsProgress(second, 20m, 0m, 100), second.Project(after));
        Assert.Equal(25m, after.Resolve(debit).Balance);
        Assert.Equal(99.99m, Assert.Single(after.Totals()).NetBalance);

        var current = PurchaseBalances.Apply(after, [new PurchaseTotal(debit, "UAH", "15.00")]);
        Assert.Equal(new SavingsProgress(second, 10m, 10m, 50), second.Project(current));
    }

    [Fact]
    public void DuplicateReplaysButCannotClaimTheSameFundsTwice()
    {
        var first = new SavingsGoal(Guid.NewGuid(), cash, "First", "UAH", 20m);
        var next = first with { Id = Guid.NewGuid(), WalletId = debit };
        Assert.True(PostgresWalletStore.CanCreate(first, []));
        Assert.False(PostgresWalletStore.CanCreate(first with { Target = 20.00m }, [first]));
        Assert.True(PostgresWalletStore.CanCreate(next, [first]));
        Assert.Throws<StorageConflictException>(() => PostgresWalletStore.CanCreate(next with { WalletId = cash }, [first]));
        Assert.Throws<StorageConflictException>(() => PostgresWalletStore.CanCreate(first with { Target = 21m }, [first]));
    }

    [Fact]
    public void RejectsUnknownCreditAndMismatchedWallets()
    {
        var goal = new SavingsGoal(Guid.NewGuid(), cash, "First", "UAH", 1m);
        var wallets = Book();
        var card = Guid.NewGuid();
        wallets.Add(new PersonalWallet(card, "owner", "Card", WalletKind.CreditCard, "UAH", 100, 1000));
        Assert.Throws<ArgumentException>(() => (goal with { WalletId = card }).Project(wallets));
        Assert.Throws<InvalidOperationException>(() => goal.Project(new PersonalWallets("another")));
        foreach (var invalid in new[]
        {
            goal with { Id = Guid.Empty }, goal with { WalletId = Guid.Empty }, goal with { Currency = "USD" },
            goal with { Name = "  " }, goal with { Name = "A\nB" }, goal with { Name = new string('x', 65) },
            goal with { Target = 0m }, goal with { Target = 0.001m }, goal with { Target = 1_000_000_000_000m }
        })
        {
            Assert.Throws<ArgumentException>(() => invalid.Project(wallets));
        }
    }

    [Fact]
    public void MalformedSavingsRecordsFailClosed()
    {
        var goal = new SavingsGoal(Guid.NewGuid(), cash, "First", "UAH", 20m);
        var valid = new DurableRecord(0, OwnedRecordCodec.Encode(1, goal));
        Assert.Equal(goal, PostgresWalletStore.DecodeGoal(valid));
        Assert.Throws<StorageUnavailableException>(() => PostgresWalletStore.DecodeGoal(valid with { Revision = 1 }));
        Assert.Throws<StorageUnavailableException>(() => PostgresWalletStore.DecodeGoal(
            new DurableRecord(0, OwnedRecordCodec.Encode(1, goal with { Name = "" }))));
    }
}
