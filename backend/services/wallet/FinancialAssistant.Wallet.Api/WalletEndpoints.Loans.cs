using FinancialAssistant.Wallet.Domain;
using FinancialAssistant.Wallet.Infrastructure;

namespace FinancialAssistant.Wallet.Api;

internal sealed record LoanRequest(string Action, Guid WalletId, string Amount, string Currency,
    string? Counterparty, Guid? LoanId, Guid? ConfirmationId);

internal static partial class WalletEndpoints
{
    public static async Task<IResult> LoansAsync(HttpContext http, PostgresWalletStore store)
    {
        var position = await store.ReadPositionAsync(Owner(http), http.RequestAborted);
        return Results.Ok(new
        {
            items = position.Loans.OrderBy(loan => loan.Id).Select(loan => new
            {
                loan.Id,
                loan.Direction,
                loan.Counterparty,
                loan.Currency,
                principal = Money(loan.Principal),
                outstanding = Money(loan.Outstanding)
            })
        });
    }

    public static Task<IResult> PreviewLoanAsync(HttpContext http, LoanRequest body, PostgresWalletStore store) =>
        LoanAsync(http, body, store, confirm: false);

    public static Task<IResult> ConfirmLoanAsync(HttpContext http, LoanRequest body, PostgresWalletStore store) =>
        LoanAsync(http, body, store, confirm: true);

    private static async Task<IResult> LoanAsync(HttpContext http, LoanRequest body, PostgresWalletStore store, bool confirm)
    {
        if (confirm != body.ConfirmationId.HasValue) { return Results.BadRequest(); }
        try
        {
            var terms = new LoanTerms(body.Action, body.WalletId, body.Currency, Amount(body.Amount), body.LoanId, body.Counterparty);
            terms.Validate();
            if (body.ConfirmationId is Guid confirmationId)
            {
                var result = await store.ConfirmLoanAsync(Owner(http), confirmationId, terms,
                    position => ProjectBalancesAsync(http, position), http.RequestAborted);
                var receipt = result.Receipt;
                return Results.Json(new
                {
                    receipt.TransactionId,
                    receipt.ConfirmationId,
                    receipt.ConfirmedAtUtc,
                    receipt.LoanId,
                    receipt.Terms.Action,
                    receipt.Terms.WalletId,
                    receipt.Terms.Currency,
                    receipt.Terms.Counterparty,
                    amount = Money(receipt.Terms.Amount)
                }, statusCode: result.Created ? 201 : 200);
            }

            var preview = await store.PreviewLoanAsync(Owner(http), terms,
                position => ProjectBalancesAsync(http, position), http.RequestAborted);
            return Results.Ok(new
            {
                terms.Action,
                terms.WalletId,
                terms.LoanId,
                terms.Counterparty,
                terms.Currency,
                amount = Money(terms.Amount),
                preview.State,
                balanceBefore = Money(preview.BalanceBefore),
                balanceAfter = Money(preview.BalanceAfter),
                outstandingBefore = Money(preview.OutstandingBefore),
                outstandingAfter = Money(preview.OutstandingAfter),
                additionalDebt = Money(preview.AdditionalDebt),
                debtRepaid = Money(preview.DebtRepaid)
            });
        }
        catch (TransferShortfallException) { return Results.UnprocessableEntity(); }
        catch (InvalidOperationException) { return Results.NotFound(); }
        catch (ArgumentException) { return Results.BadRequest(); }
    }
}
