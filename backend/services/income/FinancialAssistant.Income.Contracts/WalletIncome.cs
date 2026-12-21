namespace FinancialAssistant.Income.Contracts;

public sealed record WalletIncome(
    Guid ConfirmationId,
    Guid WalletId,
    string Amount,
    string Currency,
    string CategoryId,
    string? Merchant,
    DateOnly Date);
