using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;

namespace FinancialAssistant.Wallet.Infrastructure;

public sealed record LoanReceipt(Guid TransactionId, Guid ConfirmationId, LoanTerms Terms, DateTimeOffset ConfirmedAtUtc)
{
    public Guid LoanId => Terms.LoanId ?? TransactionId;
}

public sealed record LoanResult(LoanReceipt Receipt, bool Created);

public sealed partial class WalletPosition
{
    internal const string LoanBucket = "wallet_loans";
    private readonly Dictionary<Guid, PersonalLoan> loans = new();

    public IReadOnlyCollection<PersonalLoan> Loans => loans.Values;

    public LoanPreview PreviewLoan(WalletBalances balances, LoanTerms terms)
    {
        terms.Validate();
        var wallet = balances.Current.Resolve(terms.WalletId);
        decimal outstanding = 0m;
        var after = terms.Amount;
        if (terms.LoanId is Guid id)
        {
            if (!loans.TryGetValue(id, out var loan)) { throw new InvalidOperationException("Loan unavailable."); }
            outstanding = loan.Outstanding;
            after = loan.RemainingAfter(terms);
        }

        if (terms.WalletChange < 0)
        {
            var debit = wallet.PreviewExpense(terms.Amount, terms.Currency);
            return new(wallet.Balance, debit.BalanceAfter, outstanding, after, debit.AdditionalDebt, 0m, debit.State);
        }

        // Keep headroom even if a posted expense is later removed.
        balances.Funded.Resolve(terms.WalletId).PreviewIncome(terms.Amount, terms.Currency);
        var credit = wallet.PreviewIncome(terms.Amount, terms.Currency);
        return new(wallet.Balance, credit.BalanceAfter, outstanding, after, 0m, credit.DebtRepaid, "received");
    }

    internal static LoanReceipt DecodeLoan(DurableRecord record)
    {
        var receipt = OwnedRecordCodec.Decode<LoanReceipt>(1, record);
        if (record.Revision != 0 || receipt.Terms is null || receipt.ConfirmationId == Guid.Empty ||
            receipt.TransactionId == Guid.Empty || receipt.ConfirmedAtUtc == default || receipt.ConfirmedAtUtc.Offset != TimeSpan.Zero)
        {
            throw new StorageUnavailableException();
        }
        try { receipt.Terms.Validate(); }
        catch (ArgumentException) { throw new StorageUnavailableException(); }
        return receipt;
    }

    internal static LoanResult ReplayLoan(Guid confirmationId, LoanTerms terms, DurableRecord record)
    {
        var receipt = DecodeLoan(record);
        if (receipt.ConfirmationId != confirmationId || receipt.Terms != terms) { throw new StorageConflictException(); }
        return new(receipt, false);
    }

    // Records are paged by opaque cursor, not creation time. Resolve all openings
    // before applying repayments; positive principal reductions commute.
    internal void IncludeLoans(IEnumerable<LoanReceipt> receipts)
    {
        var payments = new List<LoanTerms>();
        try
        {
            foreach (var receipt in receipts)
            {
                var terms = receipt.Terms;
                if (openings.Resolve(terms.WalletId).Currency != terms.Currency) { throw new StorageUnavailableException(); }
                if (terms.Opening)
                {
                    var loan = new PersonalLoan(receipt.LoanId, terms.Action, terms.Counterparty!,
                        terms.Currency, terms.Amount, terms.Amount);
                    if (!loans.TryAdd(loan.Id, loan)) { throw new StorageUnavailableException(); }
                }
                else { payments.Add(terms); }
                offsets[terms.WalletId] = offsets.GetValueOrDefault(terms.WalletId) + terms.WalletChange;
            }

            foreach (var payment in payments)
            {
                if (!loans.TryGetValue(payment.LoanId!.Value, out var loan)) { throw new StorageUnavailableException(); }
                loans[loan.Id] = loan with { Outstanding = loan.RemainingAfter(payment) };
            }
        }
        catch (Exception error) when (error is InvalidOperationException or ArgumentException)
        {
            throw new StorageUnavailableException();
        }
    }
}

public sealed partial class PostgresWalletStore
{
    public Task<LoanPreview> PreviewLoanAsync(string owner, LoanTerms terms,
        Func<WalletPosition, Task<WalletBalances>> project, CancellationToken token) =>
        store.ExecuteAsync([owner], async (records, _) =>
        {
            var position = await WalletPosition.ReadAsync(records, owner);
            return position.PreviewLoan(await project(position), terms);
        }, token, portfolioOwner: owner);

    public Task<LoanResult> ConfirmLoanAsync(string owner, Guid confirmationId, LoanTerms terms,
        Func<WalletPosition, Task<WalletBalances>> project, CancellationToken token)
    {
        if (confirmationId == Guid.Empty) { throw new ArgumentException("Missing confirmation."); }
        terms.Validate();
        var key = confirmationId.ToString("N");
        return store.ExecuteAsync([owner], async (records, _) =>
        {
            var existing = await records.GetAsync(WalletPosition.LoanBucket, owner, key);
            if (existing is not null) { return WalletPosition.ReplayLoan(confirmationId, terms, existing); }

            var position = await WalletPosition.ReadAsync(records, owner);
            var preview = position.PreviewLoan(await project(position), terms);
            if (preview.State == "insufficient") { throw new TransferShortfallException(); }

            var receipt = new LoanReceipt(Guid.NewGuid(), confirmationId, terms, DateTimeOffset.UtcNow);
            if (!await records.InsertAsync(WalletPosition.LoanBucket, owner, key, OwnedRecordCodec.Encode(1, receipt)))
            {
                throw new StorageConflictException();
            }
            return new LoanResult(receipt, true);
        }, token, portfolioOwner: owner);
    }
}
