namespace FinancialAssistant.Wallet.Domain;

public sealed record PlannedBill(Guid Id, string Name, string Currency, decimal Amount, DateOnly Due)
{
    public void Validate()
    {
        if (Id == Guid.Empty || string.IsNullOrWhiteSpace(Name) || Name.Length > 64 ||
            Name != Name.Trim() || Name.Any(char.IsControl) || Due == default ||
            Currency is not ("UAH" or "USD" or "EUR" or "GBP") ||
            Amount is <= 0m or > 999_999_999_999.99m || decimal.Round(Amount, 2) != Amount)
        {
            throw new ArgumentException("Invalid planned bill.");
        }
    }
}
