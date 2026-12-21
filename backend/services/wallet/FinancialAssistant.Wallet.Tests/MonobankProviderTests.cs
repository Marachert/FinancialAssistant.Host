using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FinancialAssistant.Wallet.Infrastructure;
using Xunit;

namespace FinancialAssistant.Wallet.Tests;

public sealed class MonobankProviderTests
{
    [Fact]
    public async Task SignedConsentAndReadOnlyPreviewAreLimitedToPersonalAccounts()
    {
        using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var client = new HttpClient(new Stub(request =>
        {
            var path = request.RequestUri!.AbsolutePath;
            Assert.Equal("api.monobank.ua", request.RequestUri.Host);
            Assert.False(request.Headers.Contains("X-Token"));
            var post = request.Method == HttpMethod.Post;
            var scope = request.Headers.GetValues(post ? "X-Permissions" : "X-Request-Id").Single();
            Assert.Equal(post ? "s" : "synthetic", scope);
            var input = request.Headers.GetValues("X-Time").Single() + scope + path;
            Assert.True(signer.VerifyData(Encoding.UTF8.GetBytes(input),
                Convert.FromBase64String(request.Headers.GetValues("X-Sign").Single()),
                HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence));
            if (post)
            {
                Assert.Equal("/personal/auth/request", path);
                return Json(new { tokenRequestId = "synthetic", acceptUrl = "https://mbnk.app/auth/synthetic" });
            }

            if (path == "/personal/client-info")
            {
                return Json(new
                {
                    accounts = new[]
                    {
                        new { id = "internal", currencyCode = 980, balance = -12345, creditLimit = 50000 },
                        new { id = "other", currencyCode = 999, balance = 0, creditLimit = 0 }
                    },
                    name = "private-field"
                });
            }

            Assert.StartsWith("/personal/statement/internal/", path);
            return Json(new[]
            {
                new { time = 2, description = "Pending", amount = -200, hold = true },
                new { time = 1, description = "Cafe", amount = -815, hold = false }
            });
        }));
        var provider = new MonobankProvider(client, "test", signer, TimeProvider.System);
        var id = await provider.RequestConsentAsync(default);
        var view = await provider.PreviewAsync(id, default);
        Assert.True(view.Partial);
        var account = Assert.Single(view.Accounts!);
        Assert.Equal("-123.45", account.Balance);
        Assert.Equal("500.00", account.CreditLimit);
        Assert.Equal("-8.15", Assert.Single(account.Entries).Amount);
        Assert.DoesNotContain("private-field", JsonSerializer.Serialize(view));
        Assert.DoesNotContain("internal", JsonSerializer.Serialize(view));
    }

    [Fact]
    public async Task AccountReferencesAreScopedToConsentAccountAndCurrency()
    {
        using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var accountId = "test-account";
        var currency = 980;
        using var client = new HttpClient(new Stub(request => request.RequestUri!.AbsolutePath == "/personal/client-info"
            ? Json(new { accounts = new[] { new { id = accountId, currencyCode = currency, balance = 0, creditLimit = 0 } } })
            : Json(Array.Empty<object>())));
        var provider = new MonobankProvider(client, "test", signer, TimeProvider.System);
        async Task<string> Read(string consent)
        {
            var preview = await provider.PreviewAsync(consent, default);
            Assert.DoesNotContain(accountId, JsonSerializer.Serialize(preview));
            Assert.DoesNotContain(consent, JsonSerializer.Serialize(preview));
            return Assert.Single(preview.Accounts!).Reference;
        }

        var original = await Read("first-grant");
        Assert.Equal(original, await Read("first-grant"));
        Assert.NotEqual(original, await Read("new-grant"));
        currency = 978;
        Assert.NotEqual(original, await Read("first-grant"));
        currency = 980;
        accountId = "another-account";
        Assert.NotEqual(original, await Read("first-grant"));
    }

    [Fact]
    public async Task RejectsForeignApprovalUrlsAndNeverRequestsStatementsBeforeApproval()
    {
        using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var client = new HttpClient(new Stub(request => request.Method == HttpMethod.Post
            ? Json(new { tokenRequestId = "test", acceptUrl = "https://other.invalid/auth/test" })
            : new HttpResponseMessage(HttpStatusCode.Unauthorized)));
        var provider = new MonobankProvider(client, "test", signer, TimeProvider.System);
        await Assert.ThrowsAsync<InvalidDataException>(() => provider.RequestConsentAsync(default));
        var result = await provider.PreviewAsync("test", default);
        Assert.Null(result.Accounts);
        Assert.Equal("approval", result.State);
        Assert.Equal("https://mbnk.app/auth/test", result.ApprovalUrl);
    }

    [Theory]
    [InlineData("X-Request-Id unauthorized", false, "approval")]
    [InlineData("X-Request-Id rejected", false, "expired")]
    [InlineData("X-Request-Id expired", false, "expired")]
    [InlineData("X-Request-Id access period expired", false, "expired")]
    [InlineData("X-Request-Id rejected", true, "expired")]
    public async Task OnlyPendingConsentCanReuseTheApprovalLink(string errorDescription, bool duringStatement, string state)
    {
        using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var client = new HttpClient(new Stub(request =>
        {
            if (duringStatement && request.RequestUri!.AbsolutePath == "/personal/client-info")
            {
                return Json(new { accounts = new[] { new { id = "test", currencyCode = 980, balance = 100, creditLimit = 0 } } });
            }

            Assert.StartsWith(duringStatement ? "/personal/statement/" : "/personal/client-info", request.RequestUri!.AbsolutePath);
            return new HttpResponseMessage(HttpStatusCode.Unauthorized) { Content = JsonContent.Create(new { errorDescription }) };
        }));
        var provider = new MonobankProvider(client, "test", signer, TimeProvider.System);
        var result = await provider.PreviewAsync("test", default);
        Assert.Equal(state, result.State);
        Assert.Null(result.Accounts);
        Assert.Equal(state == "approval" ? "https://mbnk.app/auth/test" : null, result.ApprovalUrl);
    }

    private static HttpResponseMessage Json(object value) => new() { Content = JsonContent.Create(value) };

    private sealed class Stub(Func<HttpRequestMessage, HttpResponseMessage> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(send(request));
    }
}
