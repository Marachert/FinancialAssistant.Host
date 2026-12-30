using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;

namespace FinancialAssistant.Wallet.Infrastructure;

public sealed record TransferOrder(Guid ConfirmationId, Guid SourceId, Guid DestinationId, decimal Amount, string Currency)
{
    public void Validate()
    {
        if (ConfirmationId == Guid.Empty || SourceId == Guid.Empty || DestinationId == Guid.Empty ||
            SourceId == DestinationId || Amount is <= 0m or > 999_999_999_999.99m || decimal.Round(Amount, 2) != Amount ||
            Currency is not ("UAH" or "USD" or "EUR" or "GBP"))
        {
            throw new ArgumentException("Invalid wallet transfer.");
        }
    }
}

public sealed record TransferReceipt(TransferOrder Order, Guid TransactionId, DateTimeOffset ConfirmedAtUtc);
public sealed record TransferResult(TransferReceipt Receipt, bool Created);
public sealed class TransferShortfallException() : Exception("Insufficient funds for transfer.");

public sealed record WalletBalances(PersonalWallets Funded, PersonalWallets Current)
{
    public PurchaseTotal[] Purchases { get; init; } = [];

    public void CheckTransfer(TransferOrder order)
    {
        order.Validate();
        var preview = Current.PreviewTransfer(order.SourceId, order.DestinationId, order.Amount, order.Currency);
        if (preview.Source.State == "insufficient") { throw new TransferShortfallException(); }
        // Reserve headroom independently of expenses, which may later be archived.
        Funded.Resolve(order.DestinationId).PreviewIncome(order.Amount, order.Currency);
    }
}

public sealed partial class WalletPosition
{
    internal const string Bucket = "wallet_transfers";
    private readonly Dictionary<Guid, decimal> offsets = new();
    private readonly PersonalWallets openings;

    internal WalletPosition(PersonalWallets openings) => this.openings = openings;

    // Income caps must include incoming transfers but must not rely on a negative
    // offset to permit an otherwise unrepresentable opening plus income.
    public PersonalWallets CreditBase() => PurchaseBalances.Adjust(openings,
        offsets.Where(pair => pair.Value > 0).ToDictionary(pair => pair.Key, pair => pair.Value));

    public PersonalWallets Funded(PurchaseTotal[] income) =>
        PurchaseBalances.Adjust(PurchaseBalances.AddIncome(openings, income), offsets);

    internal static TransferReceipt Decode(DurableRecord record)
    {
        var receipt = OwnedRecordCodec.Decode<TransferReceipt>(1, record);
        if (record.Revision != 0 || receipt.Order is null || receipt.TransactionId == Guid.Empty ||
            receipt.ConfirmedAtUtc == default || receipt.ConfirmedAtUtc.Offset != TimeSpan.Zero)
        {
            throw new StorageUnavailableException();
        }
        try { receipt.Order.Validate(); }
        catch (ArgumentException) { throw new StorageUnavailableException(); }
        return receipt;
    }

    internal static TransferResult Replay(TransferOrder order, DurableRecord record)
    {
        var receipt = Decode(record);
        if (receipt.Order != order) { throw new StorageConflictException(); }
        return new TransferResult(receipt, false);
    }

    internal void Include(TransferOrder order)
    {
        try
        {
            if (openings.Resolve(order.SourceId).Currency != order.Currency ||
                openings.Resolve(order.DestinationId).Currency != order.Currency)
            {
                throw new StorageUnavailableException();
            }
        }
        catch (InvalidOperationException) { throw new StorageUnavailableException(); }
        offsets[order.SourceId] = offsets.GetValueOrDefault(order.SourceId) - order.Amount;
        offsets[order.DestinationId] = offsets.GetValueOrDefault(order.DestinationId) + order.Amount;
    }

    internal static async Task<WalletPosition> ReadAsync(OwnedRecordTransaction records, string owner)
    {
        var (wallets, _) = await PostgresWalletStore.ReadLockedAsync(records, owner);
        var position = new WalletPosition(wallets);
        string? cursor = null;
        do
        {
            var page = await records.ReadPageAsync(Bucket, owner, cursor);
            foreach (var item in page)
            {
                position.Include(Decode(new DurableRecord(item.Revision, item.Payload)).Order);
            }
            cursor = page.Count < 100 ? null : page[^1].Cursor;
        } while (cursor is not null);
        var loans = new List<LoanReceipt>();
        do
        {
            var page = await records.ReadPageAsync(LoanBucket, owner, cursor);
            foreach (var item in page)
            {
                loans.Add(DecodeLoan(new DurableRecord(item.Revision, item.Payload)));
            }
            cursor = page.Count < 100 ? null : page[^1].Cursor;
        } while (cursor is not null);
        position.IncludeLoans(loans);
        return position;
    }
}
