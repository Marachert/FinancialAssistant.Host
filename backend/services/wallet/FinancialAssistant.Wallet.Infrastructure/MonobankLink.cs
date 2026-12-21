using FinancialAssistant.Shared.Persistence;

namespace FinancialAssistant.Wallet.Infrastructure;

public sealed class MonobankLink(OwnedPostgresStore store)
{
    private const string Bucket = "bank_links";
    private const string Bank = "monobank";

    public async Task<BankPreview> RunAsync(string owner, string action, MonobankProvider? provider, CancellationToken token)
    {
        if (store.ServiceId != "wallet" || string.IsNullOrWhiteSpace(owner))
        {
            throw new StorageUnavailableException();
        }

        if (action == "forget")
        {
            await store.ExecuteAsync([owner], async (transaction, _) =>
            {
                var record = await transaction.GetAsync(Bucket, owner, Bank);
                if (record is not null && !await transaction.DeleteAsync(Bucket, owner, Bank, record.Revision))
                {
                    throw new StorageConflictException();
                }

                return true;
            }, token);
            return new BankPreview("idle");
        }

        if (provider is null)
        {
            return new BankPreview("disabled");
        }

        var current = await store.ExecuteAsync<string?>([owner], async (transaction, _) =>
        {
            var record = await transaction.GetAsync(Bucket, owner, Bank);
            return record is null ? null : OwnedRecordCodec.Decode<string>(1, record);
        }, token);
        if (current is not null)
        {
            return await provider.PreviewAsync(current, token);
        }

        if (action != "connect")
        {
            return new BankPreview("idle");
        }

        // Never take an approval URL or bank request ID from the browser.
        var id = await provider.RequestConsentAsync(token);
        var saved = await store.ExecuteAsync([owner], (transaction, _) =>
            transaction.InsertAsync(Bucket, owner, Bank, OwnedRecordCodec.Encode(1, id)), token);
        if (!saved)
        {
            throw new StorageConflictException();
        }

        return new BankPreview("approval", MonobankProvider.ApprovalUrl(id));
    }
}
