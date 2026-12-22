using System.Globalization;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using FinancialAssistant.Income.Application;
using FinancialAssistant.Income.Contracts;
using FinancialAssistant.Income.Domain;
using FinancialAssistant.Shared.Contracts.Events;
using FinancialAssistant.Shared.Persistence;

namespace FinancialAssistant.Income.Infrastructure.Persistence;

public sealed record IncomeResult(IncomeRecord Record, bool Created);
public sealed class IncomeWalletUnavailableException() : Exception("Wallet unavailable.");
public sealed class IncomeBalanceException() : Exception("Wallet balance limit exceeded.");

public sealed partial class WalletIncomeService(IncomePersistenceContext context, TimeProvider clock)
{
    private const string Receipts = "wallet_incomes";

    [GeneratedRegex(@"\A[0-9]{1,12}(?:\.[0-9]{1,2})?\z")]
    private static partial Regex Money();

    public async Task<IncomeResult> ConfirmAsync(HttpClient client, AuthenticationHeaderValue access,
        WalletIncome income, CancellationToken cancellationToken)
    {
        var owner = await WalletSession.OwnerAsync(client, access, cancellationToken);
        var key = income.ConfirmationId.ToString("N");
        var store = new PostgresIncomeRecordStore(context);
        // The owner lock serializes retries, corrections and the outbox write in one transaction.
        return await context.WithRecordsAsync(owner, async (records, token) =>
        {
            var opening = await VerifyWalletAsync(client, access, income, token);
            var receipt = await records.GetAsync(Receipts, owner, key);
            if (receipt is not null)
            {
                var original = IncomeRecordSnapshot.Decode(receipt, owner, immutable: true);
                var current = await store.GetAsync(owner, original.TransactionId, token);
                return Replay(income, original, current);
            }

            var item = Prepare(owner, income, clock.GetUtcNow());
            // Bound credits independently of expenses, which may later be archived.
            var active = await store.ListAsync(owner, DateOnly.MinValue, DateOnly.MaxValue, false, token);
            EnsureBalance(opening, active, item.Amount);
            if (!await store.CreateAsync(item, token) ||
                !await records.InsertAsync(Receipts, owner, key, IncomeRecordSnapshot.Encode(item)))
            {
                throw new StorageConflictException();
            }

            var publisher = new PostgresIncomeRecordEventPublisher(context);
            await publisher.PublishAsync(FinancialRecordEventTypes.IncomeCreated, item, item.TransactionId, item.TransactionId, token);
            return new IncomeResult(item, true);
        }, cancellationToken, portfolio: true);
    }

    internal static IncomeRecord Prepare(string owner, WalletIncome income, DateTimeOffset confirmedAt)
    {
        if (income.ConfirmationId == Guid.Empty || income.WalletId == Guid.Empty ||
            income.Amount is null || !Money().IsMatch(income.Amount) || income.CategoryId?.Length > 100)
        {
            throw new ArgumentException("Invalid wallet income.");
        }

        var request = new CreateIncomeRequest(decimal.Parse(income.Amount, CultureInfo.InvariantCulture),
            income.Currency, income.CategoryId, income.Merchant, income.Date);
        return IncomeManagementService.PrepareManual(owner, request, confirmedAt) with { WalletId = income.WalletId };
    }

    internal static IncomeResult Replay(WalletIncome income, IncomeRecord original, IncomeRecord? current)
    {
        // A late retry is validated as of the initial confirmation, not today's date.
        var requested = Prepare(original.UserId, income, original.ConfirmedAtUtc) with { TransactionId = original.TransactionId };
        if (requested != original)
        {
            throw new FinancialConfirmationConflictException();
        }

        if (current is null || current.UserId != original.UserId || current.TransactionId != original.TransactionId ||
            current.WalletId != original.WalletId || current.Currency != original.Currency)
        {
            throw new StorageUnavailableException();
        }

        return new IncomeResult(current, false);
    }

    public async Task<IReadOnlyList<IncomeRecord>> ListAsync(HttpClient client, AuthenticationHeaderValue access,
        CancellationToken token)
    {
        var owner = await WalletSession.OwnerAsync(client, access, token);
        var records = await new PostgresIncomeRecordStore(context)
            .ListAsync(owner, DateOnly.MinValue, DateOnly.MaxValue, false, token);
        return records.Where(record => record.WalletId.HasValue).ToArray();
    }

    internal static void EnsureBalance(WalletOpening opening, IReadOnlyList<IncomeRecord> active, decimal amount)
    {
        var balance = opening.ReadBalance();
        foreach (var record in active.Where(record => record.WalletId == opening.Id))
        {
            if (record.Currency != opening.Currency) { throw new StorageUnavailableException(); }
            balance += record.Amount;
        }

        if (balance + amount > 999_999_999_999.99m)
        {
            throw new IncomeBalanceException();
        }
    }

    internal static async Task<WalletOpening> VerifyWalletAsync(HttpClient client, AuthenticationHeaderValue access,
        WalletIncome income, CancellationToken token)
    {
        var opening = await WalletSession.FindAsync(client, access, income.WalletId, income.Currency, token);
        return opening ?? throw new IncomeWalletUnavailableException();
    }
}
