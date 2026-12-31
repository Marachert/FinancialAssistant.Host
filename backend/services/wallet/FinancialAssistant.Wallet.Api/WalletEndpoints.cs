using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;
using FinancialAssistant.Wallet.Infrastructure;

namespace FinancialAssistant.Wallet.Api;

internal sealed record SessionOwner(string UserId);
internal sealed record NewWallet(Guid Id, string Name, string Kind, string Currency, string Balance, string? CreditLimit);
internal sealed record SelectWallet(Guid Id);
internal sealed record EntryPreview(Guid? WalletId, string Amount, string Currency);
internal sealed record ConfirmTransfer(Guid ConfirmationId, Guid SourceId, Guid DestinationId, string Amount, string Currency);
internal sealed record TransferRequest(Guid SourceId, Guid DestinationId, string Amount, string Currency);

internal static partial class WalletEndpoints
{
    private static string Owner(HttpContext http) => ((SessionOwner)http.Items[typeof(SessionOwner)]!).UserId;

    public static async Task<IResult> ListAsync(HttpContext http, PostgresWalletStore store) =>
        Results.Ok(await OverviewAsync(http, store));

    public static async Task<IResult> OpeningsAsync(HttpContext http, PostgresWalletStore store) =>
        FundsView((await store.ReadPositionAsync(Owner(http), http.RequestAborted)).CreditBase());

    // Expense subtracts its locked purchases. Never call Expense from this route.
    public static async Task<IResult> FundedAsync(HttpContext http, PostgresWalletStore store) =>
        FundsView(await FundedAsync(http, await store.ReadPositionAsync(Owner(http), http.RequestAborted)));

    private static IResult FundsView(PersonalWallets wallets)
    {
        return Results.Ok(new
        {
            items = wallets.Items.Select(wallet => new
            {
                wallet.Id,
                wallet.Currency,
                kind = Kind(wallet.Kind),
                balance = Money(wallet.Balance)
            })
        });
    }

    private static async Task<PersonalWallets> CurrentAsync(HttpContext http, PostgresWalletStore store) =>
        (await store.ReadBalancesAsync(Owner(http), position => ProjectBalancesAsync(http, position), http.RequestAborted)).Current;

    private static async Task<WalletBalances> ProjectBalancesAsync(HttpContext http, WalletPosition position)
    {
        var purchases = await TotalsAsync(http, "http://127.0.0.1:8082/purchases/v1/totals");
        var funded = await FundedAsync(http, position);
        return new WalletBalances(funded, PurchaseBalances.Apply(funded, purchases)) { Purchases = purchases };
    }

    private static async Task<PersonalWallets> FundedAsync(HttpContext http, WalletPosition position) =>
        position.Funded(await TotalsAsync(http, "http://127.0.0.1:8083/incomes/v1/totals"));

    private static async Task<PurchaseTotal[]> TotalsAsync(HttpContext http, string endpoint)
    {
        using var client = http.RequestServices.GetRequiredService<IHttpClientFactory>().CreateClient("private");
        using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        request.Headers.Authorization = (AuthenticationHeaderValue)http.Items[typeof(AuthenticationHeaderValue)]!;
        using var response = await client.SendAsync(request, http.RequestAborted);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new UnauthorizedAccessException();
        }

        response.EnsureSuccessStatusCode();
        var totals = await response.Content.ReadFromJsonAsync<PurchaseTotal[]>(http.RequestAborted);
        return totals ?? throw new StorageUnavailableException();
    }

    public static async Task<IResult> TransferAsync(HttpContext http, ConfirmTransfer body, PostgresWalletStore store)
    {
        try
        {
            var order = new TransferOrder(body.ConfirmationId, body.SourceId, body.DestinationId, Amount(body.Amount), body.Currency);
            var result = await store.TransferAsync(Owner(http), order, position => ProjectBalancesAsync(http, position), http.RequestAborted);
            var receipt = result.Receipt;
            return Results.Json(new
            {
                receipt.TransactionId,
                receipt.ConfirmedAtUtc,
                receipt.Order.ConfirmationId,
                receipt.Order.SourceId,
                receipt.Order.DestinationId,
                receipt.Order.Currency,
                amount = Money(receipt.Order.Amount)
            }, statusCode: result.Created ? 201 : 200);
        }
        catch (TransferShortfallException) { return Results.UnprocessableEntity(); }
        catch (InvalidOperationException) { return Results.NotFound(); }
        catch (ArgumentException) { return Results.BadRequest(); }
    }

    public static async Task<IResult> PreviewTransferAsync(HttpContext http, TransferRequest body, PostgresWalletStore store)
    {
        if (body.SourceId == Guid.Empty || body.DestinationId == Guid.Empty || body.SourceId == body.DestinationId)
        {
            return Results.BadRequest();
        }

        var wallets = await CurrentAsync(http, store);
        try
        {
            var preview = wallets.PreviewTransfer(body.SourceId, body.DestinationId, Amount(body.Amount), body.Currency);
            return Results.Ok(new
            {
                preview.Currency,
                amount = Money(preview.Amount),
                source = new
                {
                    walletId = preview.SourceId,
                    balanceBefore = Money(wallets.Resolve(preview.SourceId).Balance),
                    balanceAfter = Money(preview.Source.BalanceAfter),
                    additionalDebt = Money(preview.Source.AdditionalDebt),
                    preview.Source.State
                },
                destination = new
                {
                    walletId = preview.DestinationId,
                    balanceBefore = Money(wallets.Resolve(preview.DestinationId).Balance),
                    balanceAfter = Money(preview.Destination.BalanceAfter),
                    debtRepaid = Money(preview.Destination.DebtRepaid)
                }
            });
        }
        catch (InvalidOperationException)
        {
            return Results.NotFound();
        }
        catch (ArgumentException)
        {
            return Results.BadRequest();
        }
    }

    public static Task<IResult> PreviewAsync(HttpContext http, EntryPreview body, PostgresWalletStore store) =>
        ProjectAsync(http, body, store, income: false);

    public static Task<IResult> PreviewIncomeAsync(HttpContext http, EntryPreview body, PostgresWalletStore store) =>
        ProjectAsync(http, body, store, income: true);

    private static async Task<IResult> ProjectAsync(HttpContext http, EntryPreview body, PostgresWalletStore store, bool income)
    {
        var wallets = await CurrentAsync(http, store);
        try
        {
            var wallet = wallets.Resolve(body.WalletId);
            var amount = Amount(body.Amount);
            if (income)
            {
                var credit = wallet.PreviewIncome(amount, body.Currency);
                return Results.Ok(new
                {
                    walletId = wallet.Id,
                    wallet.Currency,
                    amount = Money(amount),
                    balanceBefore = Money(wallet.Balance),
                    balanceAfter = Money(credit.BalanceAfter),
                    debtRepaid = Money(credit.DebtRepaid),
                    state = "income"
                });
            }

            var projection = wallet.PreviewExpense(amount, body.Currency);
            return Results.Ok(new
            {
                walletId = wallet.Id,
                wallet.Currency,
                amount = Money(amount),
                balanceBefore = Money(wallet.Balance),
                balanceAfter = Money(projection.BalanceAfter),
                additionalDebt = Money(projection.AdditionalDebt),
                projection.State
            });
        }
        catch (InvalidOperationException)
        {
            return Results.NotFound();
        }
        catch (ArgumentException)
        {
            return Results.BadRequest();
        }
    }

    public static async Task<IResult> CreateAsync(HttpContext http, NewWallet body, PostgresWalletStore store)
    {
        var owner = Owner(http);
        try
        {
            var kind = body.Kind switch
            {
                "cash" => WalletKind.Cash,
                "debit" => WalletKind.DebitCard,
                "credit" => WalletKind.CreditCard,
                _ => throw new ArgumentException("Invalid wallet kind.")
            };
            var wallet = new PersonalWallet(body.Id, owner, body.Name, kind, body.Currency,
                Amount(body.Balance), body.CreditLimit is null ? null : Amount(body.CreditLimit));
            await store.AddAsync(owner, wallet, http.RequestAborted);
            return Results.Json(await OverviewAsync(http, store), statusCode: 201);
        }
        catch (ArgumentException error) when (error.ParamName == "wallet")
        {
            return Results.Conflict();
        }
        catch (ArgumentException)
        {
            return Results.BadRequest();
        }
    }

    public static async Task<IResult> SetDefaultAsync(HttpContext http, SelectWallet body, PostgresWalletStore store)
    {
        try
        {
            await store.SetDefaultAsync(Owner(http), body.Id, http.RequestAborted);
            return Results.Ok(await OverviewAsync(http, store));
        }
        catch (InvalidOperationException)
        {
            return Results.NotFound();
        }
    }

    [GeneratedRegex(@"\A-?[0-9]{1,12}(?:\.[0-9]{1,2})?\z")]
    private static partial Regex DecimalAmount();

    private static decimal Amount(string value) =>
        value is not null && DecimalAmount().IsMatch(value)
            ? decimal.Parse(value, CultureInfo.InvariantCulture)
            : throw new ArgumentException("Invalid amount.");

    private static string Money(decimal value) => value.ToString("F2", CultureInfo.InvariantCulture);

    private static string Kind(WalletKind kind) => kind switch
    {
        WalletKind.Cash => "cash",
        WalletKind.DebitCard => "debit",
        WalletKind.CreditCard => "credit",
        _ => throw new InvalidOperationException()
    };

    private static async Task<object> OverviewAsync(HttpContext http, PostgresWalletStore store)
    {
        var overview = await store.ReadOverviewAsync(Owner(http),
            position => ProjectBalancesAsync(http, position), http.RequestAborted);
        return View(overview, DateOnly.FromDateTime(DateTime.UtcNow));
    }

    private static object? DailyView(DailySpending? daily) => daily is null ? null : new
    {
        daily.AsOf,
        daily.CoversWeek,
        daily.ActiveDays,
        state = daily.Remaining.HasValue ? "ready" : "insufficient_history",
        week = Money(daily.Week),
        spentToday = Money(daily.SpentToday),
        saved = Money(daily.Saved),
        borrowed = Money(daily.Borrowed),
        committed = Money(daily.Committed),
        available = Money(daily.Available),
        average = daily.Average is decimal average ? Money(average) : null,
        remaining = daily.Remaining is decimal remaining ? Money(remaining) : null
    };

    private static object PlanView(WeeklyPlan plan, DailySpending? daily) => new
    {
        plan.Version,
        target = plan.Target is decimal target ? Money(target) : null,
        score = plan.Score(daily)
    };

    internal sealed record PlanRequest(string Currency,
        [property: System.Text.Json.Serialization.JsonRequired] string? Target,
        [property: System.Text.Json.Serialization.JsonRequired] long Version);

    public static async Task<IResult> SetPlanAsync(HttpContext http, PlanRequest body, PostgresWalletStore store)
    {
        try
        {
            var plan = new WeeklyPlan(body.Currency, body.Target is null ? null : Amount(body.Target), body.Version);
            var version = await store.SetPlanAsync(Owner(http), plan, http.RequestAborted);
            return Results.Ok(new { body.Currency, version });
        }
        catch (ArgumentException) { return Results.BadRequest(); }
    }

    internal sealed record ReminderRequest([property: System.Text.Json.Serialization.JsonRequired] long Version,
        string Action, DateOnly AsOf);

    public static async Task<IResult> ChangeReminderAsync(HttpContext http, ReminderRequest body, PostgresWalletStore store)
    {
        try
        {
            var version = await store.ChangeReminderAsync(Owner(http), body.Version, body.Action, body.AsOf, http.RequestAborted);
            return Results.Ok(new { version });
        }
        catch (ArgumentException) { return Results.BadRequest(); }
    }

    private static object View(WalletOverview overview, DateOnly today) => new
    {
        overview.Wallets.DefaultWalletId,
        reminder = new
        {
            overview.Reminder.Version,
            overview.Reminder.Enabled,
            asOf = today,
            visible = overview.Reminder.Visible(today)
        },
        items = overview.Wallets.Items.Select(wallet => new
        {
            wallet.Id,
            wallet.Name,
            kind = Kind(wallet.Kind),
            wallet.Currency,
            balance = Money(wallet.Balance),
            creditLimit = wallet.CreditLimit is decimal limit ? Money(limit) : null,
            unusedCredit = wallet.UnusedCredit is decimal unused ? Money(unused) : null
        }),
        totals = overview.Wallets.Totals().Select(group => new
        {
            group.Currency,
            ownFunds = Money(group.OwnFunds),
            creditDebt = Money(group.CreditDebt),
            netBalance = Money(group.NetBalance),
            bills = overview.Bills.Where(bill => bill.Currency == group.Currency).Select(bill => new
            {
                bill.Id,
                bill.Name,
                bill.Due,
                amount = Money(bill.Amount)
            }),
            plan = PlanView(overview.Plans[group.Currency], overview.Daily[group.Currency]),
            daily = DailyView(overview.Daily[group.Currency])
        })
    };
}
