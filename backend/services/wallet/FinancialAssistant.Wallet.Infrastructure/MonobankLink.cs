using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;

namespace FinancialAssistant.Wallet.Infrastructure;

public sealed class MonobankLink(OwnedPostgresStore store)
{
    private const string Bucket = "bank_links";
    private const string Bank = "monobank";
    private const string Cards = "monobank_cards";
    private sealed record Card(string Reference, string Currency, Guid? WalletId, bool Visible);

    public Task<bool> MapAsync(string owner, string reference, Guid walletId, bool unlink, CancellationToken token)
    {
        if (store.ServiceId != "wallet" || string.IsNullOrWhiteSpace(owner))
        {
            throw new StorageUnavailableException();
        }

        return store.ExecuteAsync([owner], async (transaction, _) =>
        {
            var record = await transaction.GetAsync(Bucket, owner, Cards);
            if (record is null || await transaction.GetAsync(Bucket, owner, Bank) is null)
            {
                return false;
            }

            var cards = OwnedRecordCodec.Decode<Card[]>(1, record);
            var index = Array.FindIndex(cards, card => card.Visible && card.Reference == reference);
            if (index < 0)
            {
                return false;
            }

            var card = cards[index];
            var wallets = (await PostgresWalletStore.ReadLockedAsync(transaction, owner)).Wallets;
            var target = wallets.Items.FirstOrDefault(wallet => wallet.Id == walletId);
            if (target is null || target.Kind == WalletKind.Cash || target.Currency != card.Currency ||
                (card.WalletId.HasValue && card.WalletId != walletId) ||
                (!unlink && cards.Any(other => other.Reference != reference && other.WalletId == walletId)))
            {
                return false;
            }

            cards[index] = card with { WalletId = unlink ? null : walletId };
            return await transaction.ReplaceAsync(Bucket, owner, Cards, record.Revision, OwnedRecordCodec.Encode(1, cards));
        }, token);
    }

    private Task<BankPreview> BindAsync(string owner, string consent, BankPreview view, CancellationToken token) =>
        store.ExecuteAsync([owner], async (transaction, _) =>
        {
            // Provider I/O runs outside the transaction. Do not resurrect a disconnected grant.
            var current = await transaction.GetAsync(Bucket, owner, Bank);
            if (current is null || OwnedRecordCodec.Decode<string>(1, current) != consent)
            {
                throw new StorageConflictException();
            }

            var record = await transaction.GetAsync(Bucket, owner, Cards);
            var saved = record is null ? [] : OwnedRecordCodec.Decode<Card[]>(1, record);
            var accounts = view.Accounts ?? [];
            if (accounts.Select(a => a.Reference).Distinct().Count() != accounts.Count)
            {
                throw new InvalidDataException();
            }

            // Partial previews must not lose or reassign a previously linked card.
            var cards = saved.Where(c => c.WalletId.HasValue).ToDictionary(c => c.Reference, c => c with { Visible = false });
            foreach (var item in accounts)
            {
                cards[item.Reference] = new Card(item.Reference, item.Currency, cards.GetValueOrDefault(item.Reference)?.WalletId, true);
            }

            var updated = cards.Values.OrderBy(c => c.Reference, StringComparer.Ordinal).ToArray();
            if (!saved.SequenceEqual(updated))
            {
                var payload = OwnedRecordCodec.Encode(1, updated);
                var written = record is null
                    ? await transaction.InsertAsync(Bucket, owner, Cards, payload)
                    : await transaction.ReplaceAsync(Bucket, owner, Cards, record.Revision, payload);
                if (!written)
                {
                    throw new StorageConflictException();
                }
            }

            return view with
            {
                Accounts = view.Accounts?.Select(a => a with { WalletId = cards[a.Reference].WalletId }).ToArray(),
                ReservedWalletIds = view.State == "ready"
                    ? updated.Where(c => !c.Visible && c.WalletId.HasValue).Select(c => c.WalletId!.Value).ToArray()
                    : null
            };
        }, token);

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

                var cards = await transaction.GetAsync(Bucket, owner, Cards);
                if (cards is not null && !await transaction.DeleteAsync(Bucket, owner, Cards, cards.Revision))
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
            var preview = await provider.PreviewAsync(current, token);
            return await BindAsync(owner, current, preview, token);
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
