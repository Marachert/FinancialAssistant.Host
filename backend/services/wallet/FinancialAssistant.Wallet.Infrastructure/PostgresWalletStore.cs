using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;

namespace FinancialAssistant.Wallet.Infrastructure;

public sealed class PostgresWalletStore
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
