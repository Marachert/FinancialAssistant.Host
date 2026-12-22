namespace FinancialAssistant.Wallet.Domain;

public sealed record SavingsGoal(Guid Id, Guid WalletId, string Name, string Currency, decimal Target)
{
    public void Validate()
    {
        if (Id == Guid.Empty || WalletId == Guid.Empty || string.IsNullOrWhiteSpace(Name) ||
            Name.Length > 64 || Name != Name.Trim() || Name.Any(char.IsControl) ||
            Currency is not ("UAH" or "USD" or "EUR" or "GBP") ||
            Target is <= 0m or > 999_999_999_999.99m || decimal.Round(Target, 2) != Target)
        {
            throw new ArgumentException("Invalid savings goal.");
        }
    }

    public SavingsProgress Project(PersonalWallets book)
    {
        Validate();
        var wallet = book.Resolve(WalletId);
        if (wallet.Kind == WalletKind.CreditCard || Currency != wallet.Currency)
        {
            throw new ArgumentException("A matching cash or debit wallet is required.");
        }

        // Floor percentages so a goal one cent short never displays 100%.
        var saved = Math.Min(Target, wallet.OwnFunds);
        return new SavingsProgress(this, saved, Target - saved, (int)decimal.Floor(saved * 100m / Target));
    }
}

public sealed record SavingsProgress(SavingsGoal Goal, decimal Saved, decimal Remaining, int Percent);
