using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace FinancialAssistant.Wallet.Infrastructure;

public sealed record BankPreview(string State, string? ApprovalUrl = null, IReadOnlyList<BankAccount>? Accounts = null,
    bool Partial = false, IReadOnlyList<Guid>? ReservedWalletIds = null);
public sealed record BankAccount(string Currency, string Balance, string CreditLimit, IReadOnlyList<BankEntry> Entries,
    string Reference, Guid? WalletId = null);
public sealed record BankEntry(long Time, string Description, string Amount);

public sealed partial class MonobankProvider(HttpClient client, string keyId, ECDsa signer, TimeProvider clock)
{
    private sealed record Authorization(string TokenRequestId, string AcceptUrl);
    private sealed record AccessError(string ErrorDescription);
    private sealed record Profile(Account[] Accounts);
    private sealed record Account(string Id, int CurrencyCode, [property: JsonRequired] long Balance,
        [property: JsonRequired] long CreditLimit);
    private sealed record Entry(long Time, string? Description, [property: JsonRequired] long Amount, bool Hold);

    [GeneratedRegex(@"\A[A-Za-z0-9_-]{1,128}\z")]
    private static partial Regex Identifier();

    internal static string ApprovalUrl(string id)
    {
        if (string.IsNullOrEmpty(id) || !Identifier().IsMatch(id))
        {
            throw new InvalidDataException();
        }

        return "https://mbnk.app/auth/" + id;
    }

    internal async Task<string> RequestConsentAsync(CancellationToken token)
    {
        using var response = await SendAsync("/personal/auth/request", null, token);
        response.EnsureSuccessStatusCode();
        var grant = await response.Content.ReadFromJsonAsync<Authorization>(token);
        if (grant is null || grant.AcceptUrl != ApprovalUrl(grant.TokenRequestId))
        {
            throw new InvalidDataException();
        }

        return grant.TokenRequestId;
    }

    internal async Task<BankPreview> PreviewAsync(string id, CancellationToken token)
    {
        var url = ApprovalUrl(id);
        using var response = await SendAsync("/personal/client-info", id, token);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return await ConsentStateAsync(response, url, token);
        }

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return new BankPreview("expired");
        }

        response.EnsureSuccessStatusCode();
        var profile = await response.Content.ReadFromJsonAsync<Profile>(token);
        if (profile?.Accounts is null)
        {
            throw new InvalidDataException();
        }

        var output = new List<BankAccount>();
        var partial = profile.Accounts.Length > 5;
        var now = clock.GetUtcNow().ToUnixTimeSeconds();
        foreach (var account in profile.Accounts.Take(5))
        {
            var currency = account?.CurrencyCode switch
            {
                980 => "UAH",
                840 => "USD",
                978 => "EUR",
                826 => "GBP",
                _ => null
            };
            if (currency is null || string.IsNullOrEmpty(account?.Id) || !Identifier().IsMatch(account.Id))
            {
                partial = true;
                continue;
            }

            var path = FormattableString.Invariant($"/personal/statement/{account.Id}/{now - 604800}/{now}");
            using var statement = await SendAsync(path, id, token);
            if (statement.StatusCode == HttpStatusCode.Unauthorized)
            {
                return await ConsentStateAsync(statement, url, token);
            }

            statement.EnsureSuccessStatusCode();
            var entries = await statement.Content.ReadFromJsonAsync<Entry[]>(token) ?? throw new InvalidDataException();
            var posted = entries.Where(row => row is not null && !row.Hold && row.Time > 0)
                .OrderByDescending(row => row.Time).Take(5)
                .Select(row => new BankEntry(row.Time, row.Description is { Length: > 90 } text
                    ? text[..90] : row.Description ?? "", Money(row.Amount))).ToArray();
            // A different grant or currency must not inherit a previous account association.
            var reference = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{id}:{account.Id}:{currency}")));
            output.Add(new BankAccount(currency, Money(account.Balance), Money(account.CreditLimit), posted, reference));
        }

        return new BankPreview("ready", Accounts: output, Partial: partial);
    }

    private static async Task<BankPreview> ConsentStateAsync(HttpResponseMessage response, string url, CancellationToken token)
    {
        var error = response.Content.Headers.ContentLength == 0
            ? null : await response.Content.ReadFromJsonAsync<AccessError>(token);
        return error?.ErrorDescription switch
        {
            "X-Request-Id rejected" or "X-Request-Id expired" or "X-Request-Id access period expired"
                => new BankPreview("expired"),
            "X-Request-Id unauthorized" or null => new BankPreview("approval", url),
            _ => throw new InvalidDataException()
        };
    }

    private static string Money(long minor) => (minor / 100m).ToString("F2", CultureInfo.InvariantCulture);

    private async Task<HttpResponseMessage> SendAsync(string path, string? id, CancellationToken token)
    {
        var time = clock.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var input = Encoding.UTF8.GetBytes(time + (id ?? "s") + path);
        var signature = signer.SignData(input, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
        using var request = new HttpRequestMessage(id is null ? HttpMethod.Post : HttpMethod.Get,
            "https://api.monobank.ua" + path);
        request.Headers.Add("X-Key-Id", keyId);
        request.Headers.Add("X-Time", time);
        request.Headers.Add(id is null ? "X-Permissions" : "X-Request-Id", id ?? "s");
        request.Headers.Add("X-Sign", Convert.ToBase64String(signature));
        return await client.SendAsync(request, token);
    }
}
