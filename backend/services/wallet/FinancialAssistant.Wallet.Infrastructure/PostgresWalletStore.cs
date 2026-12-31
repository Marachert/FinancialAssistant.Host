using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;

namespace FinancialAssistant.Wallet.Infrastructure;

public sealed partial class PostgresWalletStore
{
    private const string Bucket = "personal_wallets";
    private const string Record = "portfolio";
    private readonly OwnedPostgresStore store;

    public PostgresWalletStore(OwnedPostgresStore store)
    {
        if (store.ServiceId != "wallet")
        {
            throw new ArgumentException("Wallet storage is required.", nameof(store));
        }

        this.store = store;
    }

    public Task<PersonalWallets> ReadAsync(string owner, CancellationToken token = default) =>
        RunAsync(owner, null, token);

    public Task<PersonalWallets> AddAsync(string owner, PersonalWallet wallet, CancellationToken token = default) =>
        RunAsync(owner, wallets => wallets.Add(wallet), token);

    public Task<PersonalWallets> SetDefaultAsync(string owner, Guid id, CancellationToken token = default) =>
        RunAsync(owner, wallets => wallets.SetDefault(id), token);

    // Private callers already hold the cross-service portfolio gate.
    public Task<WalletPosition> ReadPositionAsync(string owner, CancellationToken token) =>
        store.ExecuteAsync([owner], (records, _) => WalletPosition.ReadAsync(records, owner), token);

    public Task<WalletBalances> ReadBalancesAsync(string owner, Func<WalletPosition, Task<WalletBalances>> project,
        CancellationToken token) =>
        store.ExecuteAsync([owner], async (records, _) =>
            await project(await WalletPosition.ReadAsync(records, owner)), token, portfolioOwner: owner);

    public Task<WalletOverview> ReadOverviewAsync(string owner, Func<WalletPosition, Task<WalletBalances>> project,
        CancellationToken token) =>
        store.ExecuteAsync([owner], async (records, _) =>
        {
            var position = await WalletPosition.ReadAsync(records, owner);
            var balances = await project(position);
            var goals = await ActiveAsync(records, owner);
            var bills = await BillsAsync(records, owner);
            var plans = new Dictionary<string, WeeklyPlan>();
            foreach (var total in balances.Current.Totals())
            {
                plans.Add(total.Currency, await ReadPlanAsync(records, owner, total.Currency));
            }
            return WalletOverview.Create(balances, position.Loans, goals, DateOnly.FromDateTime(DateTime.UtcNow), bills)
                with
            { Plans = plans, Reminder = await ReadReminderAsync(records, owner) };
        }, token, portfolioOwner: owner);

    public Task<TransferResult> TransferAsync(string owner, TransferOrder order,
        Func<WalletPosition, Task<WalletBalances>> project, CancellationToken token)
    {
        order.Validate();
        var key = order.ConfirmationId.ToString("N");
        return store.ExecuteAsync([owner], async (records, _) =>
        {
            var existing = await records.GetAsync(WalletPosition.Bucket, owner, key);
            if (existing is not null) { return WalletPosition.Replay(order, existing); }

            var balances = await project(await WalletPosition.ReadAsync(records, owner));
            balances.CheckTransfer(order);
            // Both legs are derived from this one immutable, owner-scoped receipt.
            var receipt = new TransferReceipt(order, Guid.NewGuid(), DateTimeOffset.UtcNow);
            if (!await records.InsertAsync(WalletPosition.Bucket, owner, key, OwnedRecordCodec.Encode(1, receipt)))
            {
                throw new StorageConflictException();
            }
            return new TransferResult(receipt, true);
        }, token, portfolioOwner: owner);
    }

    internal static async Task<(PersonalWallets Wallets, DurableRecord? Record)> ReadLockedAsync(
        OwnedRecordTransaction transaction, string owner)
    {
        var record = await transaction.GetAsync(Bucket, owner, Record);
        return (record is null ? new PersonalWallets(owner) : WalletCodec.Decode(owner, record), record);
    }

    // Keep the default and its wallets in one encrypted, revision-checked record.
    private Task<PersonalWallets> RunAsync(string owner, Action<PersonalWallets>? change, CancellationToken token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        return store.ExecuteAsync<PersonalWallets>([owner], async (transaction, _) =>
        {
            var (wallets, record) = await ReadLockedAsync(transaction, owner);
            if (change is null)
            {
                return wallets;
            }

            change(wallets);
            var payload = WalletCodec.Encode(wallets);
            var saved = record is null
                ? await transaction.InsertAsync(Bucket, owner, Record, payload)
                : await transaction.ReplaceAsync(Bucket, owner, Record, record.Revision, payload);
            if (!saved)
            {
                throw new StorageConflictException();
            }

            return wallets;
        }, token);
    }
}
