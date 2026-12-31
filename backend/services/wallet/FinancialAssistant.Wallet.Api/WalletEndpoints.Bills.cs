using FinancialAssistant.Wallet.Domain;
using FinancialAssistant.Wallet.Infrastructure;

namespace FinancialAssistant.Wallet.Api;

internal sealed record BillRequest(Guid Id, string Name, string Currency, string Amount, DateOnly Due);
internal sealed record ReleaseBill(Guid Id);

internal static partial class WalletEndpoints
{
    public static async Task<IResult> AddBillAsync(HttpContext http, BillRequest body, PostgresWalletStore store)
    {
        try
        {
            var bill = new PlannedBill(body.Id, body.Name, body.Currency, Amount(body.Amount), body.Due);
            var created = await store.AddBillAsync(Owner(http), bill, http.RequestAborted);
            return Results.Json(new { bill.Id }, statusCode: created ? 201 : 200);
        }
        catch (ArgumentException) { return Results.BadRequest(); }
    }

    public static async Task<IResult> ReleaseBillAsync(HttpContext http, ReleaseBill body, PostgresWalletStore store)
    {
        if (body.Id == Guid.Empty) { return Results.BadRequest(); }
        try
        {
            await store.ReleaseBillAsync(Owner(http), body.Id, http.RequestAborted);
            return Results.Ok(new { body.Id });
        }
        catch (InvalidOperationException) { return Results.NotFound(); }
    }
}
