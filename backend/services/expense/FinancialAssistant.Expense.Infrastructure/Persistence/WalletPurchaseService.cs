using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using FinancialAssistant.Expense.Application;
using FinancialAssistant.Expense.Contracts;
using FinancialAssistant.Expense.Domain;
using FinancialAssistant.Shared.Contracts.Events;
using FinancialAssistant.Shared.Persistence;

namespace FinancialAssistant.Expense.Infrastructure.Persistence;

public sealed record PurchaseResult(ExpenseRecord Record, bool Created);
public sealed class PurchaseWalletUnavailableException() : Exception("Wallet unavailable.");

public sealed partial class WalletPurchaseService(ExpensePersistenceContext context, TimeProvider clock)
{
    private const string Receipts = "wallet_purchases";
    private sealed record Identity(string UserId);
    private sealed record Wallet(Guid Id, string Currency);
    private sealed record WalletList(Wallet[] Items);

    [GeneratedRegex(@"\A[0-9]{1,12}(?:\.[0-9]{1,2})?\z")]
    private static partial Regex Money();

    public async Task<PurchaseResult> ConfirmAsync(HttpClient client, AuthenticationHeaderValue access,
        WalletPurchase purchase, CancellationToken cancellationToken)
    {
        var owner = await VerifyWalletAsync(client, access, purchase, cancellationToken);
        var key = purchase.ConfirmationId.ToString("N");
        var store = new PostgresExpenseRecordStore(context);
        // The owner lock serializes retries, corrections and the outbox write in one transaction.
        return await context.WithRecordsAsync(owner, async (records, token) =>
        {
            var receipt = await records.GetAsync(Receipts, owner, key);
            if (receipt is not null)
            {
                var original = ExpenseRecordSnapshot.Decode(receipt, owner, immutable: true);
                var current = await store.GetAsync(owner, original.TransactionId, token);
                return Replay(purchase, original, current);
            }

            var item = Prepare(owner, purchase, clock.GetUtcNow());
            if (!await store.CreateAsync(item, token) ||
                !await records.InsertAsync(Receipts, owner, key, ExpenseRecordSnapshot.Encode(item)))
            {
                throw new StorageConflictException();
            }

            var publisher = new PostgresExpenseRecordEventPublisher(context);
            await publisher.PublishAsync(FinancialRecordEventTypes.ExpenseCreated, item, item.TransactionId, item.TransactionId, token);
            return new PurchaseResult(item, true);
        }, cancellationToken);
    }

    internal static ExpenseRecord Prepare(string owner, WalletPurchase purchase, DateTimeOffset confirmedAt)
    {
        if (purchase.ConfirmationId == Guid.Empty || purchase.WalletId == Guid.Empty ||
            purchase.Amount is null || !Money().IsMatch(purchase.Amount) || purchase.CategoryId?.Length > 100)
        {
            throw new ArgumentException("Invalid wallet purchase.");
        }

        var request = new CreateExpenseRequest(decimal.Parse(purchase.Amount, CultureInfo.InvariantCulture),
            purchase.Currency, purchase.CategoryId, purchase.Merchant, purchase.Date);
        return ExpenseManagementService.PrepareManual(owner, request, confirmedAt) with { WalletId = purchase.WalletId };
    }

    internal static PurchaseResult Replay(WalletPurchase purchase, ExpenseRecord original, ExpenseRecord? current)
    {
        // A late retry is validated as of the initial confirmation, not today's date.
        var requested = Prepare(original.UserId, purchase, original.ConfirmedAtUtc) with { TransactionId = original.TransactionId };
        if (requested != original)
        {
            throw new FinancialConfirmationConflictException();
        }

        if (current is null || current.UserId != original.UserId || current.TransactionId != original.TransactionId ||
            current.WalletId != original.WalletId || current.Currency != original.Currency)
        {
            throw new StorageUnavailableException();
        }

        return new PurchaseResult(current, false);
    }

    internal static async Task<string> VerifyWalletAsync(HttpClient client, AuthenticationHeaderValue access,
        WalletPurchase purchase, CancellationToken token)
    {
        if (!string.Equals(access.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(access.Parameter))
        {
            throw new UnauthorizedAccessException();
        }

        var identity = await GetAsync<Identity>("http://127.0.0.1:8080/auth/v1/me");
        if (string.IsNullOrWhiteSpace(identity.UserId) || identity.UserId != identity.UserId.Trim())
        {
            throw new UnauthorizedAccessException();
        }

        var wallets = await GetAsync<WalletList>("http://127.0.0.1:8081/wallets/v1");
        if (wallets.Items is null || !wallets.Items.Any(w => w.Id == purchase.WalletId && w.Currency == purchase.Currency))
        {
            throw new PurchaseWalletUnavailableException();
        }

        return identity.UserId;

        async Task<T> GetAsync<T>(string path)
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
}
