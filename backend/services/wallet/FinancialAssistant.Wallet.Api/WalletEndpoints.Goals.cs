using FinancialAssistant.Wallet.Domain;
using FinancialAssistant.Wallet.Infrastructure;

namespace FinancialAssistant.Wallet.Api;

internal sealed record GoalRequest(Guid Id, Guid WalletId, string Name, string Currency, string Target);
internal sealed record RetireGoal(Guid Id);

internal static partial class WalletEndpoints
{
    public static async Task<IResult> GoalsAsync(HttpContext http, PostgresWalletStore store)
    {
        var goals = await store.SavingsAsync(Owner(http), position => ProjectBalancesAsync(http, position), http.RequestAborted);
        return Results.Ok(new
        {
            items = goals.Select(item => new
            {
                item.Goal.Id,
                item.Goal.WalletId,
                item.Goal.Name,
                item.Goal.Currency,
                target = Money(item.Goal.Target),
                saved = Money(item.Saved),
                remaining = Money(item.Remaining),
                item.Percent
            })
        });
    }

    public static async Task<IResult> AddGoalAsync(HttpContext http, GoalRequest body, PostgresWalletStore store)
    {
        try
        {
            var goal = new SavingsGoal(body.Id, body.WalletId, body.Name, body.Currency, Amount(body.Target));
            var created = await store.AddGoalAsync(Owner(http), goal, http.RequestAborted);
            return Results.Json(new { goal.Id }, statusCode: created ? 201 : 200);
        }
        catch (InvalidOperationException) { return Results.NotFound(); }
        catch (ArgumentException) { return Results.BadRequest(); }
    }

    public static async Task<IResult> RetireGoalAsync(HttpContext http, RetireGoal body, PostgresWalletStore store)
    {
        if (body.Id == Guid.Empty) { return Results.BadRequest(); }
        try
        {
            await store.RetireGoalAsync(Owner(http), body.Id, http.RequestAborted);
            return Results.Ok(new { body.Id });
        }
        catch (InvalidOperationException) { return Results.NotFound(); }
    }
}
