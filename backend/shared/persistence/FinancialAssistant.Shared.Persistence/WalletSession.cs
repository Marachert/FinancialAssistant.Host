using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace FinancialAssistant.Shared.Persistence;

public sealed record WalletOpening(Guid Id, string Currency, string Kind, string Balance)
{
    public decimal ReadBalance()
    {
        if (Kind is not ("cash" or "debit" or "credit") ||
            !decimal.TryParse(Balance, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var balance) || balance is < -999_999_999_999.99m or > 999_999_999_999.99m ||
            balance.ToString("F2", CultureInfo.InvariantCulture) != Balance)
        {
            throw new StorageUnavailableException();
        }

        return balance;
    }
}

public static class WalletSession
{
    private sealed record Identity(string UserId);
    private sealed record WalletList(WalletOpening[] Items);

    public static async Task<(string Owner, WalletOpening? Opening)> FindAsync(HttpClient client,
        AuthenticationHeaderValue access, Guid walletId, string currency, CancellationToken token, bool includeIncome = false)
    {
        var owner = await OwnerAsync(client, access, token);
        var endpoint = includeIncome ? "http://127.0.0.1:8081/wallets/v1/funded" : "http://127.0.0.1:8081/wallets/v1/openings";
        var wallets = await GetAsync<WalletList>(client, access, endpoint, token);
        if (wallets.Items is null) { throw new StorageUnavailableException(); }
        return (owner, wallets.Items.FirstOrDefault(w => w.Id == walletId && w.Currency == currency));
    }

    public static async Task<string> OwnerAsync(HttpClient client, AuthenticationHeaderValue access, CancellationToken token)
    {
        if (!string.Equals(access.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(access.Parameter))
        {
            throw new UnauthorizedAccessException();
        }

        var identity = await GetAsync<Identity>(client, access, "http://127.0.0.1:8080/auth/v1/me", token);
        if (string.IsNullOrWhiteSpace(identity.UserId) || identity.UserId != identity.UserId.Trim())
        {
            throw new UnauthorizedAccessException();
        }

        return identity.UserId;
    }

    private static async Task<T> GetAsync<T>(HttpClient client, AuthenticationHeaderValue access, string path, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = access;
        using var response = await client.SendAsync(request, token);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new UnauthorizedAccessException();
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(token) ?? throw new StorageUnavailableException();
    }
}
