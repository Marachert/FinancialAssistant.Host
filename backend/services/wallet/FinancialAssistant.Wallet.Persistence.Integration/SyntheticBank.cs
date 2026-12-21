using System.Net.Http.Json;
using System.Security.Cryptography;
using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Infrastructure;

internal sealed class SyntheticBank(bool reorder) : HttpMessageHandler
{
    public static async Task<bool> CheckAsync(OwnedPostgresStore storage, string owner, string other, Guid cash, Guid card, bool restart)
    {
        using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var http = new HttpClient(new SyntheticBank(restart));
        var provider = new MonobankProvider(http, "fixture", signer, TimeProvider.System);
        var bank = new MonobankLink(storage);
        if (!restart)
        {
            await bank.RunAsync(owner, "connect", provider, default);
            var initial = (await bank.RunAsync(owner, "preview", provider, default)).Accounts!;
            var reference = initial[0].Reference;
            return !await bank.MapAsync(owner, reference, cash, false, default) &&
                !await bank.MapAsync(other, reference, card, false, default) &&
                !await bank.MapAsync(owner, initial[2].Reference, card, false, default) &&
                await bank.MapAsync(owner, reference, card, false, default) &&
                !await bank.MapAsync(owner, initial[1].Reference, card, false, default);
        }

        var accounts = (await bank.RunAsync(owner, "preview", provider, default)).Accounts!;
        var linked = accounts.Single(item => item.WalletId == card);
        if (linked.Balance != "-25.10" || accounts[0].WalletId is not null ||
            !await bank.MapAsync(owner, linked.Reference, card, true, default) ||
            !await bank.MapAsync(owner, linked.Reference, card, false, default))
        {
            return false;
        }

        await bank.RunAsync(owner, "forget", null, default);
        if (await bank.MapAsync(owner, linked.Reference, card, false, default) ||
            (await bank.RunAsync(owner, "preview", provider, default)).State != "idle")
        {
            return false;
        }

        Console.WriteLine("Pulso: synthetic bank mapping, reorder, isolation, unlink and disconnect verified.");
        return true;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var accounts = new[]
        {
            new { id = "first", currencyCode = 980, balance = -2510, creditLimit = 30000 },
            new { id = "second", currencyCode = 980, balance = 100, creditLimit = 0 },
            new { id = "other", currencyCode = 978, balance = 0, creditLimit = 0 }
        };
        if (reorder)
        {
            Array.Reverse(accounts);
        }

        object result = request.RequestUri!.AbsolutePath switch
        {
            "/personal/auth/request" => new { tokenRequestId = "fixture", acceptUrl = "https://mbnk.app/auth/fixture" },
            "/personal/client-info" => new { accounts },
            _ => Array.Empty<object>()
        };
        return Task.FromResult(new HttpResponseMessage { Content = JsonContent.Create(result) });
    }
}
