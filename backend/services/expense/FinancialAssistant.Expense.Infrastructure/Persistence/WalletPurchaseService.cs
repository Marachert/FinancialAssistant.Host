using System.Globalization;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using FinancialAssistant.Expense.Application;
using FinancialAssistant.Expense.Contracts;
using FinancialAssistant.Expense.Domain;
using FinancialAssistant.Shared.Contracts.Events;
using FinancialAssistant.Shared.Persistence;

namespace FinancialAssistant.Expense.Infrastructure.Persistence;

public sealed record PurchaseResult(ExpenseRecord Record, bool Created);
public sealed class PurchaseWalletUnavailableException() : Exception("Wallet unavailable.");
public sealed class PurchaseBalanceException() : Exception("Insufficient wallet balance.");

public sealed partial class WalletPurchaseService(ExpensePersistenceContext context, TimeProvider clock)
{
    private const string Receipts = "wallet_purchases";

    [GeneratedRegex(@"\A[0-9]{1,12}(?:\.[0-9]{1,2})?\z")]
    private static partial Regex Money();

    public async Task<PurchaseResult> ConfirmAsync(HttpClient client, AuthenticationHeaderValue access,
        WalletPurchase purchase, CancellationToken cancellationToken)
    {
        var owner = await WalletSession.OwnerAsync(client, access, cancellationToken);
        var key = purchase.ConfirmationId.ToString("N");
        var store = new PostgresExpenseRecordStore(context);
        // The owner lock serializes retries, corrections and the outbox write in one transaction.
        return await context.WithRecordsAsync(owner, async (records, token) =>
        {
            var opening = await VerifyWalletAsync(client, access, purchase, token);
            var receipt = await records.GetAsync(Receipts, owner, key);
            if (receipt is not null)
            {
                var original = ExpenseRecordSnapshot.Decode(receipt, owner, immutable: true);
                var current = await store.GetAsync(owner, original.TransactionId, token);
                return Replay(purchase, original, current);
            }

            var item = Prepare(owner, purchase, clock.GetUtcNow());
            // Re-read posted expenses under the same owner lock as the insert. Replays need no new funds.
            var active = await store.ListAsync(owner, DateOnly.MinValue, DateOnly.MaxValue, false, token);
            EnsureBalance(opening, active, item.Amount);
            if (!await store.CreateAsync(item, token) ||
                !await records.InsertAsync(Receipts, owner, key, ExpenseRecordSnapshot.Encode(item)))
            {
                throw new StorageConflictException();
            }

            var publisher = new PostgresExpenseRecordEventPublisher(context);
            await publisher.PublishAsync(FinancialRecordEventTypes.ExpenseCreated, item, item.TransactionId, item.TransactionId, token);
            return new PurchaseResult(item, true);
        }, cancellationToken, portfolio: true);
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

    public async Task<IReadOnlyList<ExpenseRecord>> ListAsync(HttpClient client, AuthenticationHeaderValue access,
        CancellationToken token)
    {
        var owner = await WalletSession.OwnerAsync(client, access, token);
        var records = await new PostgresExpenseRecordStore(context)
            .ListAsync(owner, DateOnly.MinValue, DateOnly.MaxValue, false, token);
        return records.Where(record => record.WalletId.HasValue).ToArray();
    }

    internal static void EnsureBalance(WalletOpening opening, IReadOnlyList<ExpenseRecord> active, decimal amount)
    {
        var balance = opening.ReadBalance();
        foreach (var record in active.Where(record => record.WalletId == opening.Id))
        {
            if (record.Currency != opening.Currency) { throw new StorageUnavailableException(); }
            balance -= record.Amount;
        }

        // A credit limit is advisory for recorded expenses, not a source of funds.
        if (balance - amount < (opening.Kind == "credit" ? -999_999_999_999.99m : 0m))
        {
            throw new PurchaseBalanceException();
        }
    }

    internal static async Task<WalletOpening> VerifyWalletAsync(HttpClient client, AuthenticationHeaderValue access,
        WalletPurchase purchase, CancellationToken token)
    {
        var opening = await WalletSession.FindAsync(client, access, purchase.WalletId, purchase.Currency, token,
            includeIncome: true);
        return opening ?? throw new PurchaseWalletUnavailableException();
    }
}
