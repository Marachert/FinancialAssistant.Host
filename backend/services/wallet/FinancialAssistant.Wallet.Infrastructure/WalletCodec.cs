using System.Text.Json.Serialization;
using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;

namespace FinancialAssistant.Wallet.Infrastructure;

internal static class WalletCodec
{
    private sealed record Portfolio(string Owner, Guid DefaultId, Entry[] Items);

    private sealed record Entry(Guid Id, string Name, WalletKind Kind, string Currency,
        [property: JsonRequired] decimal Balance, [property: JsonRequired] decimal? CreditLimit);

    internal static byte[] Encode(PersonalWallets wallets)
    {
        if (wallets.DefaultWalletId is not Guid selected || wallets.Items.Count > 100 ||
            wallets.Items.Any(item => item.Name.Length > 100))
        {
            throw new ArgumentException("Invalid wallet portfolio size or name length.", nameof(wallets));
        }

        var items = wallets.Items.Select(item => new Entry(item.Id, item.Name, item.Kind,
            item.Currency, item.Balance, item.CreditLimit)).ToArray();
        return OwnedRecordCodec.Encode(1, new Portfolio(wallets.OwnerId, selected, items));
    }

    internal static PersonalWallets Decode(string owner, DurableRecord record)
    {
        var data = OwnedRecordCodec.Decode<Portfolio>(1, record);
        if (data.Owner != owner || data.Items is not { Length: > 0 and <= 100 })
        {
            throw new StorageUnavailableException();
        }

        try
        {
            var wallets = new PersonalWallets(owner);
            foreach (var item in data.Items)
            {
                if (item?.Name is not { Length: <= 100 })
                {
                    throw new StorageUnavailableException();
                }

                wallets.Add(new PersonalWallet(item.Id, owner, item.Name, item.Kind, item.Currency,
                    item.Balance, item.CreditLimit));
            }

            wallets.SetDefault(data.DefaultId);
            return wallets;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            throw new StorageUnavailableException();
        }
    }
}
