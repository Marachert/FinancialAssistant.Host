using FinancialAssistant.Shared.Persistence;

namespace FinancialAssistant.Wallet.Infrastructure;

public sealed record WeeklyPlan(string Currency, decimal? Target, long Version)
{
    internal void Validate()
    {
        if (Currency is not ("UAH" or "USD" or "EUR" or "GBP") || Version < 0 ||
            Target is decimal amount && (amount is <= 0m or > 999_999_999_999.99m || decimal.Round(amount, 2) != amount))
        {
            throw new ArgumentException("Invalid weekly target.");
        }
    }

    // Compare a completed window to the chosen target, not the owner's wealth or available credit.
    public int? Score(DailySpending? daily)
    {
        if (Target is not decimal target || daily?.Average is null) { return null; }
        return daily.Week <= target ? 100 : (int)decimal.Floor(100m * target / daily.Week);
    }

    internal WeeklyPlan Apply(WeeklyPlan request)
    {
        request.Validate();
        if (Currency != request.Currency) { throw new StorageConflictException(); }
        if (Version == request.Version) { return request with { Version = checked(Version + 1) }; }
        if (Version - 1 == request.Version && Target == request.Target) { return this; }
        throw new StorageConflictException();
    }
}

public sealed partial class PostgresWalletStore
{
    private const string Weekly = "weekly_plans";

    private static async Task<WeeklyPlan> ReadPlanAsync(OwnedRecordTransaction records, string owner, string currency)
    {
        var record = await records.GetAsync(Weekly, owner, currency);
        if (record is null) { return new WeeklyPlan(currency, null, 0); }
        var plan = OwnedRecordCodec.Decode<WeeklyPlan>(1, record);
        if (plan.Currency != currency || plan.Version <= 0 || plan.Version - 1 != record.Revision)
        {
            throw new StorageUnavailableException();
        }
        try { plan.Validate(); }
        catch (ArgumentException) { throw new StorageUnavailableException(); }
        return plan;
    }

    public Task<long> SetPlanAsync(string owner, WeeklyPlan request, CancellationToken token) =>
        store.ExecuteAsync([owner], async (records, _) =>
        {
            request.Validate();
            var (wallets, _) = await ReadLockedAsync(records, owner);
            if (!wallets.Items.Any(item => item.Currency == request.Currency))
            {
                throw new ArgumentException("Unknown currency.");
            }
            var current = await ReadPlanAsync(records, owner, request.Currency);
            var next = current.Apply(request);
            if (next == current) { return current.Version; }
            // Clearing retains the version so a delayed write cannot resurrect the target.
            var payload = OwnedRecordCodec.Encode(1, next);
            var saved = current.Version == 0
                ? await records.InsertAsync(Weekly, owner, request.Currency, payload)
                : await records.ReplaceAsync(Weekly, owner, request.Currency, current.Version - 1, payload);
            if (!saved) { throw new StorageConflictException(); }
            return next.Version;
        }, token);
}
