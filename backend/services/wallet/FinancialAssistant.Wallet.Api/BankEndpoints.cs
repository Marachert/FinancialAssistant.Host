using System.Security.Cryptography;
using FinancialAssistant.Wallet.Infrastructure;

namespace FinancialAssistant.Wallet.Api;

internal sealed record BankCommand(string Action, string? Reference = null, Guid? WalletId = null);

internal static class BankEndpoints
{
    public static async Task<IResult> MonobankAsync(HttpContext context, BankCommand command,
        MonobankLink link, IHttpClientFactory clients, IConfiguration configuration)
    {
        var owner = ((SessionOwner)context.Items[typeof(SessionOwner)]!).UserId;
        if (command.Action is "map" or "unmap")
        {
            if (command.Reference is not { Length: 64 } || command.WalletId is not Guid walletId || walletId == Guid.Empty)
            {
                return Results.BadRequest();
            }

            if (!configuration.GetValue<bool>("Pulso:Monobank:Enabled"))
            {
                return Results.Ok(new BankPreview("disabled"));
            }

            var saved = await link.MapAsync(owner, command.Reference, walletId, command.Action == "unmap", context.RequestAborted);
            return saved ? Results.Ok(new BankPreview("mapped")) : Results.Conflict();
        }

        if (command.Action is not ("connect" or "preview" or "forget") || command.Reference is not null || command.WalletId is not null)
        {
            return Results.BadRequest();
        }

        try
        {
            if (command.Action == "forget" || !configuration.GetValue<bool>("Pulso:Monobank:Enabled"))
            {
                return Results.Ok(await link.RunAsync(owner, command.Action, null, context.RequestAborted));
            }

            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
            deadline.CancelAfter(TimeSpan.FromSeconds(9));
            using var signer = ECDsa.Create();
            signer.ImportFromPem(await File.ReadAllTextAsync("/run/secrets/monobank_private", deadline.Token));
            if (signer.ExportParameters(false).Curve.Oid.Value != "1.3.132.0.10")
            {
                return Results.StatusCode(503);
            }

            var key = (await File.ReadAllTextAsync("/run/secrets/monobank_id", deadline.Token)).Trim();
            using var client = clients.CreateClient("monobank");
            var provider = new MonobankProvider(client, key, signer, TimeProvider.System);
            return Results.Ok(await link.RunAsync(owner, command.Action, provider, deadline.Token));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException
            or CryptographicException or ArgumentException or FormatException)
        {
            return Results.StatusCode(503);
        }
    }
}
