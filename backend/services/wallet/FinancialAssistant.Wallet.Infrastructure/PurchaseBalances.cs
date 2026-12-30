using System.Globalization;
using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;

namespace FinancialAssistant.Wallet.Infrastructure;

public sealed record PurchaseDay(DateOnly Date, string Amount);
public sealed record PurchaseWindow(DateOnly AsOf, bool CoversWeek, PurchaseDay[] Days);
public sealed record PurchaseTotal(Guid WalletId, string Currency, string Amount, PurchaseWindow? Window = null);

public static class PurchaseBalances
{
    // A derived book is for display and previews only. Never persist it as the opening balance.
    public static PersonalWallets Apply(PersonalWallets openings, PurchaseTotal[] totals) =>
        Project(openings, totals, credit: false);

    public static PersonalWallets AddIncome(PersonalWallets openings, PurchaseTotal[] totals) =>
        Project(openings, totals, credit: true);

    internal static decimal ParseAmount(string value)
    {
        if (!decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ||
            amount is <= 0 or > 1_999_999_999_999.98m ||
            amount.ToString("F2", CultureInfo.InvariantCulture) != value)
        {
            throw new StorageUnavailableException();
        }
        return amount;
    }

    private static PersonalWallets Project(PersonalWallets openings, PurchaseTotal[] totals, bool credit)
    {
        var amounts = new Dictionary<Guid, decimal>();
        foreach (var total in totals)
        {
            if (total is null || !openings.Items.Any(w => w.Id == total.WalletId && w.Currency == total.Currency))
            {
                throw new StorageUnavailableException();
            }
            var amount = ParseAmount(total.Amount);
            if (!amounts.TryAdd(total.WalletId, credit ? amount : -amount))
            {
                throw new StorageUnavailableException();
            }
        }

        return Adjust(openings, amounts);
    }

    internal static PersonalWallets Adjust(PersonalWallets openings, IReadOnlyDictionary<Guid, decimal> amounts)
    {
        var result = new PersonalWallets(openings.OwnerId);
        try
        {
            foreach (var wallet in openings.Items)
            {
                result.Add(new PersonalWallet(wallet.Id, wallet.OwnerId, wallet.Name, wallet.Kind,
                    wallet.Currency, wallet.Balance + amounts.GetValueOrDefault(wallet.Id), wallet.CreditLimit));
            }
        }
        catch (ArgumentException) { throw new StorageUnavailableException(); }

        if (openings.DefaultWalletId is Guid selected) { result.SetDefault(selected); }
        return result;
    }
}
