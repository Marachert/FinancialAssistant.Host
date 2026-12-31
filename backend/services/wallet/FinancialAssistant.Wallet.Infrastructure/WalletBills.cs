using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;

namespace FinancialAssistant.Wallet.Infrastructure;

public sealed partial class PostgresWalletStore
{
    private const string Bills = "planned_bills";
    private const string Released = "released_bills";

    internal static PlannedBill DecodeBill(DurableRecord record)
    {
        var bill = OwnedRecordCodec.Decode<PlannedBill>(1, record);
        if (record.Revision != 0) { throw new StorageUnavailableException(); }
        try { bill.Validate(); }
        catch (ArgumentException) { throw new StorageUnavailableException(); }
        return bill;
    }

    private static async Task<PlannedBill[]> BillsAsync(OwnedRecordTransaction records, string owner)
    {
        var page = await records.ReadPageAsync(Bills, owner);
        var bills = page.Select(row => DecodeBill(new DurableRecord(row.Revision, row.Payload))).ToArray();
        if (bills.Length > 50 || bills.DistinctBy(item => item.Id).Count() != bills.Length)
        {
            throw new StorageUnavailableException();
        }
        return bills.OrderBy(item => item.Due).ThenBy(item => item.Id).ToArray();
    }

    public Task<bool> AddBillAsync(string owner, PlannedBill bill, CancellationToken token) =>
        store.ExecuteAsync([owner], async (records, _) =>
        {
            bill.Validate();
            var key = bill.Id.ToString("N");
            if (await records.GetAsync(Released, owner, key) is not null) { throw new StorageConflictException(); }
            var active = await BillsAsync(records, owner);
            if (active.Contains(bill)) { return false; }
            if (active.Any(item => item.Id == bill.Id)) { throw new StorageConflictException(); }
            if (active.Length >= 50) { throw new ArgumentException("Too many planned bills."); }
            var (wallets, _) = await ReadLockedAsync(records, owner);
            if (!wallets.Items.Any(item => item.Currency == bill.Currency))
            {
                throw new ArgumentException("Unknown currency.");
            }
            if (!await records.InsertAsync(Bills, owner, key, OwnedRecordCodec.Encode(1, bill)))
            {
                throw new StorageConflictException();
            }
            return true;
        }, token);

    public Task<bool> ReleaseBillAsync(string owner, Guid id, CancellationToken token) =>
        store.ExecuteAsync([owner], async (records, _) =>
        {
            var key = id.ToString("N");
            if (await records.GetAsync(Released, owner, key) is not null) { return false; }
            var current = await records.GetAsync(Bills, owner, key);
            if (current is null) { throw new InvalidOperationException("Bill unavailable."); }
            // Keep only the released ID to reject delayed creation retries.
            if (DecodeBill(current).Id != id) { throw new StorageUnavailableException(); }
            if (!await records.InsertAsync(Released, owner, key, OwnedRecordCodec.Encode(1, id)) ||
                !await records.DeleteAsync(Bills, owner, key, current.Revision))
            {
                throw new StorageConflictException();
            }
            return true;
        }, token);
}
