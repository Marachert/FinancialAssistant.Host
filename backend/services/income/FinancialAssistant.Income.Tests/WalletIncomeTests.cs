using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FinancialAssistant.Income.Contracts;
using FinancialAssistant.Income.Domain;
using FinancialAssistant.Income.Infrastructure.Persistence;
using FinancialAssistant.Shared.Persistence;
using Xunit;

namespace FinancialAssistant.Income.Tests;

public sealed class WalletIncomeTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static WalletIncome Order() => new(Guid.NewGuid(), Guid.NewGuid(), "85.50", "UAH",
        "income.salary", "Test Employer", new DateOnly(2026, 11, 30));

    [Fact]
    public void RepeatAfterCorrectionAndArchiveReturnsCurrentRecordButChecksOriginalTerms()
    {
        var order = Order();
        var initial = WalletIncomeService.Prepare("owner", order, At);
        var receipt = new DurableRecord(0, IncomeRecordSnapshot.Encode(initial));
        var original = IncomeRecordSnapshot.Decode(receipt, "owner", immutable: true);
        Assert.Equal(order.WalletId, original.WalletId);
        Assert.Equal(85.50m, original.Amount);
        Assert.Equal(IncomeRecordOrigins.Manual, original.Origin);
        var current = original with
        {
            Revision = 2,
            UpdatedAtUtc = At.AddDays(1),
            Amount = 15m,
            Status = IncomeRecordStatuses.Archived
        };
        var retry = WalletIncomeService.Replay(order with { Amount = "85.5" }, original, current);
        Assert.False(retry.Created);
        Assert.Equal(current, retry.Record);
        foreach (var changed in new[]
        {
            order with { Amount = "15" }, order with { WalletId = Guid.NewGuid() }, order with { Currency = "EUR" },
            order with { Merchant = null }, order with { CategoryId = "income.interest" }, order with { Date = order.Date.AddDays(1) }
        })
        {
            Assert.Throws<FinancialConfirmationConflictException>(() => WalletIncomeService.Replay(changed, original, current));
        }

        Assert.Throws<StorageUnavailableException>(() => WalletIncomeService.Replay(order, original, null));
        Assert.Throws<StorageUnavailableException>(() => WalletIncomeService.Replay(order, original, current with { UserId = "other" }));
    }

    [Fact]
    public void RejectInvalidIdentityAmountsAndCategoryBeforeWriting()
    {
        var order = Order();
        foreach (var value in new[] { "0", "-1", "1.001", "1e2", "12,20", "1234567890123", "1\n" })
        {
            Assert.Throws<ArgumentException>(() => WalletIncomeService.Prepare("owner", order with { Amount = value }, At));
        }

        Assert.Throws<ArgumentException>(() => WalletIncomeService.Prepare("owner", order with { WalletId = Guid.Empty }, At));
        Assert.Throws<ArgumentException>(() => WalletIncomeService.Prepare("owner", order with { ConfirmationId = Guid.Empty }, At));
        Assert.Throws<ArgumentException>(() => WalletIncomeService.Prepare("owner", order with { CategoryId = "expense.food" }, At));
        Assert.Throws<ArgumentException>(() => WalletIncomeService.Prepare("owner", order with { Date = default }, At));
    }

    [Fact]
    public void IncomeRespectsTheWalletCeilingAndCanPayDownNegativeBalances()
    {
        var order = Order();
        var initial = WalletIncomeService.Prepare("owner", order, At);
        var other = initial with { WalletId = Guid.NewGuid() };
        var wallet = new WalletOpening(order.WalletId, "UAH", "cash", "999999999900.00");
        WalletIncomeService.EnsureBalance(wallet, [initial, other], 14.49m);
        Assert.Throws<IncomeBalanceException>(() => WalletIncomeService.EnsureBalance(wallet, [initial], 14.50m));
        WalletIncomeService.EnsureBalance(wallet with { Kind = "credit", Balance = "-100.00" }, [initial], 100m);
        Assert.Throws<StorageUnavailableException>(() =>
            WalletIncomeService.EnsureBalance(wallet, [initial with { Currency = "USD" }], 1m));
    }

    [Fact]
    public async Task BothPrivateServicesMustVerifyTheSameSessionAndMatchingWallet()
    {
        var order = Order();
        var access = new AuthenticationHeaderValue("Bearer", Guid.NewGuid().ToString("N"));
        var calls = new List<string>();
        var denied = "";
        using var http = new HttpClient(new Stub(request =>
        {
            Assert.Equal(access, request.Headers.Authorization);
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Null(request.Content);
            var path = request.RequestUri!.AbsoluteUri;
            calls.Add(path);
            if (path == denied) { return new HttpResponseMessage(HttpStatusCode.Unauthorized); }
            return new HttpResponseMessage
            {
                Content = path switch
                {
                    "http://127.0.0.1:8080/auth/v1/me" => JsonContent.Create(new { userId = "owner" }),
                    "http://127.0.0.1:8081/wallets/v1/openings" => JsonContent.Create(new
                    {
                        items = new[] { new { id = order.WalletId, currency = "UAH", kind = "cash", balance = "100.00" } }
                    }),
                    _ => throw new InvalidOperationException()
                }
            };
        }));
        async Task<string> Verify(WalletIncome request)
        {
            var owner = await WalletSession.OwnerAsync(http, access, default);
            await WalletIncomeService.VerifyWalletAsync(http, access, request, default);
            return owner;
        }
        Assert.Equal("owner", await Verify(order));
        Assert.Equal(2, calls.Count);
        await Assert.ThrowsAsync<IncomeWalletUnavailableException>(() => Verify(order with { WalletId = Guid.NewGuid() }));
        await Assert.ThrowsAsync<IncomeWalletUnavailableException>(() => Verify(order with { Currency = "USD" }));
        denied = calls[1];
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Verify(order));
        denied = calls[0];
        calls.Clear();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Verify(order));
        Assert.Single(calls);
    }

    private sealed class Stub(Func<HttpRequestMessage, HttpResponseMessage> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(send(request));
    }
}
