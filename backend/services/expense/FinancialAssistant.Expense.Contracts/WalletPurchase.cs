namespace FinancialAssistant.Expense.Contracts;

public sealed record WalletPurchase(
    Guid ConfirmationId,
    Guid WalletId,
    string Amount,
    string Currency,
    string CategoryId,
    string? Merchant,
    DateOnly Date);
