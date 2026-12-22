using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;
using FinancialAssistant.Wallet.Infrastructure;
using Xunit;

namespace FinancialAssistant.Wallet.Tests;

public sealed class TransferTests
{
    private readonly Guid cash = Guid.NewGuid();
    private readonly Guid debit = Guid.NewGuid();

    private PersonalWallets Book()
    {
        var book = new PersonalWallets("owner");
        book.Add(new PersonalWallet(cash, "owner", "Cash", WalletKind.Cash, "UAH", 0));
        book.Add(new PersonalWallet(debit, "owner", "Debit", WalletKind.DebitCard, "UAH", 1));
        return book;
    }

    private TransferOrder Move() => new(Guid.NewGuid(), cash, debit, 10.25m, "UAH");

    [Fact]
    public void BothLegsUseConfirmedFundsButNotIncomeOrExpenseHistory()
    {
        var order = Move();
        var position = new WalletPosition(Book());
        PurchaseTotal[] income = [new(cash, "UAH", "12.25")];
        PurchaseTotal[] expenses = [new(cash, "UAH", "2.00")];
        var funded = position.Funded(income);
        var before = new WalletBalances(funded, PurchaseBalances.Apply(funded, expenses));
        before.CheckTransfer(order);
        Assert.Throws<TransferShortfallException>(() => before.CheckTransfer(order with { Amount = 10.26m }));
        position.Include(order);
        funded = position.Funded(income);
        var after = new WalletBalances(funded, PurchaseBalances.Apply(funded, expenses));
        Assert.Equal(0m, after.Current.Resolve(cash).Balance);
        Assert.Equal(11.25m, after.Current.Resolve(debit).Balance);
        Assert.Equal(before.Current.Totals(), after.Current.Totals());
        Assert.Equal(0m, position.CreditBase().Resolve(cash).Balance);
        Assert.Equal(11.25m, position.CreditBase().Resolve(debit).Balance);
        Assert.Throws<TransferShortfallException>(() => after.CheckTransfer(order));
        after.CheckTransfer(order with { SourceId = debit, DestinationId = cash, Amount = 11.25m });
    }

    [Fact]
    public void ReplayRequiresOriginalWalletsAmountAndCurrency()
    {
        var order = Move();
        var receipt = new TransferReceipt(order, Guid.NewGuid(), DateTimeOffset.UtcNow);
        var durable = new DurableRecord(0, OwnedRecordCodec.Encode(1, receipt));
        var replay = WalletPosition.Replay(order with { Amount = 10.250m }, durable);
        Assert.False(replay.Created);
        Assert.Equal(receipt, replay.Receipt);
        foreach (var change in new[]
        {
            order with { Amount = 1m }, order with { Currency = "EUR" },
            order with { DestinationId = Guid.NewGuid() }, order with { SourceId = Guid.NewGuid() }
        })
        {
            Assert.Throws<StorageConflictException>(() => WalletPosition.Replay(change, durable));
        }
        Assert.Throws<StorageUnavailableException>(() => WalletPosition.Replay(order, durable with { Revision = 1 }));
        Assert.Throws<StorageUnavailableException>(() => WalletPosition.Decode(
            new DurableRecord(0, OwnedRecordCodec.Encode(1, receipt with { Order = order with { Amount = -1m } }))));
    }

    [Fact]
    public void InvalidTransferCannotBeAppliedToAnotherPortfolio()
    {
        var order = Move();
        var position = new WalletPosition(Book());
        Assert.Throws<StorageUnavailableException>(() => position.Include(order with { Currency = "EUR" }));
        Assert.Throws<StorageUnavailableException>(() => position.Include(order with { DestinationId = Guid.NewGuid() }));
        foreach (var invalid in new[]
        {
            order with { Amount = 0m }, order with { Amount = 0.001m }, order with { Currency = "ZZZ" },
            order with { ConfirmationId = Guid.Empty }, order with { SourceId = debit }, order with { DestinationId = Guid.Empty }
        })
        {
            Assert.Throws<ArgumentException>(() => invalid.Validate());
        }
    }
}
