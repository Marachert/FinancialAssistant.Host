namespace FinancialAssistant.Wallet.Domain;

public enum WalletKind
{
    Cash = 1,
    DebitCard,
    CreditCard
}

public sealed class PersonalWallet
{
    private const decimal MaximumAmount = 999_999_999_999.99m;

    public PersonalWallet(Guid id, string ownerId, string name, WalletKind kind,
        string currency, decimal balance, decimal? creditLimit = null)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Wallet ID is required.", nameof(id));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind));
        }

        Currency = currency.Trim().ToUpperInvariant();
        if (Currency is not ("UAH" or "USD" or "EUR" or "GBP"))
        {
            throw new ArgumentException("Unsupported wallet currency.", nameof(currency));
        }

        if (!IsMoney(balance) || (kind != WalletKind.CreditCard && balance < 0))
        {
            throw new ArgumentOutOfRangeException(nameof(balance));
        }

        if (creditLimit is decimal limit && (kind != WalletKind.CreditCard || limit < 0 || !IsMoney(limit)))
        {
            throw new ArgumentOutOfRangeException(nameof(creditLimit));
        }

        Id = id;
        OwnerId = ownerId;
        Name = name.Trim();
        Kind = kind;
        Balance = balance;
        CreditLimit = creditLimit;
    }

    public Guid Id { get; }
    public string OwnerId { get; }
    public string Name { get; }
    public WalletKind Kind { get; }
    public string Currency { get; }
    public decimal Balance { get; }
    public decimal? CreditLimit { get; }
    public decimal OwnFunds => Math.Max(Balance, 0m);
    public decimal CreditDebt => Math.Max(-Balance, 0m);

    // A real balance may be over limit. Do not truncate the debt or infer an unknown limit.
    public decimal? UnusedCredit => CreditLimit is decimal limit ? Math.Max(0m, limit - CreditDebt) : null;

    private static bool IsMoney(decimal value) =>
        value is >= -MaximumAmount and <= MaximumAmount && decimal.Round(value, 2) == value;
}
