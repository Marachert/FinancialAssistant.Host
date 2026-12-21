using System.Globalization;
using System.Text.RegularExpressions;
using FinancialAssistant.Wallet.Domain;
using FinancialAssistant.Wallet.Infrastructure;

namespace FinancialAssistant.Wallet.Api;

internal sealed record SessionOwner(string UserId);
internal sealed record NewWallet(Guid Id, string Name, string Kind, string Currency, string Balance, string? CreditLimit);
internal sealed record SelectWallet(Guid Id);
internal sealed record ExpensePreview(Guid? WalletId, string Amount, string Currency);

internal static partial class WalletEndpoints
{
    private static string Owner(HttpContext http) => ((SessionOwner)http.Items[typeof(SessionOwner)]!).UserId;

    public static async Task<IResult> ListAsync(HttpContext http, PostgresWalletStore store) =>
        Results.Ok(View(await store.ReadAsync(Owner(http), http.RequestAborted)));

    public static async Task<IResult> PreviewAsync(HttpContext http, ExpensePreview body, PostgresWalletStore store)
    {
        var wallets = await store.ReadAsync(Owner(http), http.RequestAborted);
        try
        {
            var wallet = wallets.Resolve(body.WalletId);
            var amount = Amount(body.Amount);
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
            var result = await store.AddAsync(owner, wallet, http.RequestAborted);
            return Results.Json(View(result), statusCode: 201);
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
            return Results.Ok(View(await store.SetDefaultAsync(Owner(http), body.Id, http.RequestAborted)));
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

    private static object View(PersonalWallets wallets) => new
    {
        wallets.DefaultWalletId,
        items = wallets.Items.Select(wallet => new
        {
            wallet.Id,
            wallet.Name,
            kind = wallet.Kind switch
            {
                WalletKind.Cash => "cash",
                WalletKind.DebitCard => "debit",
                WalletKind.CreditCard => "credit",
                _ => throw new InvalidOperationException()
            },
            wallet.Currency,
            balance = Money(wallet.Balance),
            creditLimit = wallet.CreditLimit is decimal limit ? Money(limit) : null,
            unusedCredit = wallet.UnusedCredit is decimal unused ? Money(unused) : null
        }),
        totals = wallets.Totals().Select(group => new
        {
            group.Currency,
            ownFunds = Money(group.OwnFunds),
            creditDebt = Money(group.CreditDebt),
            netBalance = Money(group.NetBalance)
        })
    };
}
