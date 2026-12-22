namespace FinancialAssistant.Wallet.Domain;

public sealed record LoanTerms(string Action, Guid WalletId, string Currency, decimal Amount,
    Guid? LoanId, string? Counterparty)
{
    public bool Opening => Action is "lend" or "borrow";
    public decimal WalletChange => Action is "lend" or "repay" ? -Amount : Amount;

    public void Validate()
    {
        if (Action is not ("lend" or "borrow" or "collect" or "repay") ||
            WalletId == Guid.Empty || Currency is not ("UAH" or "USD" or "EUR" or "GBP") ||
            Amount is <= 0m or > 999_999_999_999.99m || decimal.Round(Amount, 2) != Amount)
        {
            throw new ArgumentException("Invalid loan terms.");
        }

        if (Opening)
        {
            if (LoanId.HasValue || string.IsNullOrWhiteSpace(Counterparty) || Counterparty.Length > 64 ||
                Counterparty != Counterparty.Trim() || Counterparty.Any(char.IsControl))
            {
                throw new ArgumentException("Expected a counterparty alias for a new loan.");
            }
        }
        else if (LoanId is null || LoanId == Guid.Empty || Counterparty is not null)
        {
            throw new ArgumentException("Expected an existing loan for repayment.");
        }
    }
}

public sealed record PersonalLoan(Guid Id, string Direction, string Counterparty, string Currency,
    decimal Principal, decimal Outstanding)
{
    public decimal RemainingAfter(LoanTerms payment)
    {
        payment.Validate();
        if (payment.LoanId != Id || payment.Currency != Currency ||
            payment.Action != (Direction == "lend" ? "collect" : "repay") || payment.Amount > Outstanding)
        {
            throw new ArgumentException("Payment does not match the outstanding principal.");
        }
        return Outstanding - payment.Amount;
    }
}

public sealed record LoanPreview(decimal BalanceBefore, decimal BalanceAfter, decimal OutstandingBefore,
    decimal OutstandingAfter, decimal AdditionalDebt, decimal DebtRepaid, string State);
