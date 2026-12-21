using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FinancialAssistant.Expense.Contracts;
using FinancialAssistant.Expense.Domain;
using FinancialAssistant.Expense.Infrastructure.Persistence;
using FinancialAssistant.Shared.Persistence;
using Xunit;

namespace FinancialAssistant.Expense.Tests;

public sealed class WalletPurchaseTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static WalletPurchase Order() => new(Guid.NewGuid(), Guid.NewGuid(), "85.50", "UAH",
        "expense.food", "Test Cafe", new DateOnly(2026, 11, 30));

    [Fact]
    public void RepeatAfterCorrectionAndArchiveReturnsCurrentRecordButChecksOriginalTerms()
    {
        var order = Order();
        var initial = WalletPurchaseService.Prepare("owner", order, At);
        var receipt = new DurableRecord(0, ExpenseRecordSnapshot.Encode(initial));
        var original = ExpenseRecordSnapshot.Decode(receipt, "owner", immutable: true);
        Assert.Equal(order.WalletId, original.WalletId);
        Assert.Equal(85.50m, original.Amount);
        Assert.Equal(ExpenseRecordOrigins.Manual, original.Origin);
        var current = original with
        {
            Revision = 2,
            UpdatedAtUtc = At.AddDays(1),
            Amount = 15m,
            Status = ExpenseRecordStatuses.Archived
        };
        var retry = WalletPurchaseService.Replay(order with { Amount = "85.5" }, original, current);
        Assert.False(retry.Created);
        Assert.Equal(current, retry.Record);
        foreach (var changed in new[]
        {
            order with { Amount = "15" }, order with { WalletId = Guid.NewGuid() }, order with { Currency = "EUR" },
            order with { Merchant = null }, order with { CategoryId = "expense.travel" }, order with { Date = order.Date.AddDays(1) }
        })
        {
            Assert.Throws<FinancialConfirmationConflictException>(() => WalletPurchaseService.Replay(changed, original, current));
        }

        Assert.Throws<StorageUnavailableException>(() => WalletPurchaseService.Replay(order, original, null));
        Assert.Throws<StorageUnavailableException>(() => WalletPurchaseService.Replay(order, original, current with { UserId = "other" }));
    }

    [Fact]
    public void RejectInvalidIdentityAmountsAndCategoryBeforeWriting()
    {
        var order = Order();
        foreach (var value in new[] { "0", "-1", "1.001", "1e2", "12,20", "1234567890123", "1\n" })
        {
            Assert.Throws<ArgumentException>(() => WalletPurchaseService.Prepare("owner", order with { Amount = value }, At));
        }

        Assert.Throws<ArgumentException>(() => WalletPurchaseService.Prepare("owner", order with { WalletId = Guid.Empty }, At));
        Assert.Throws<ArgumentException>(() => WalletPurchaseService.Prepare("owner", order with { ConfirmationId = Guid.Empty }, At));
        Assert.Throws<ArgumentException>(() => WalletPurchaseService.Prepare("owner", order with { CategoryId = "income.pay" }, At));
        Assert.Throws<ArgumentException>(() => WalletPurchaseService.Prepare("owner", order with { Date = default }, At));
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
                    "http://127.0.0.1:8081/wallets/v1" => JsonContent.Create(new { items = new[] { new { id = order.WalletId, currency = "UAH" } } }),
                    _ => throw new InvalidOperationException()
                }
            };
        }));
        Task<string> Verify(WalletPurchase request) => WalletPurchaseService.VerifyWalletAsync(http, access, request, default);
        Assert.Equal("owner", await Verify(order));
        Assert.Equal(2, calls.Count);
        await Assert.ThrowsAsync<PurchaseWalletUnavailableException>(() => Verify(order with { WalletId = Guid.NewGuid() }));
        await Assert.ThrowsAsync<PurchaseWalletUnavailableException>(() => Verify(order with { Currency = "USD" }));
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
