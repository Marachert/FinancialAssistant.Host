using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;

namespace FinancialAssistant.Wallet.Infrastructure;

public sealed partial class PostgresWalletStore
{
    private const string Goals = "savings_goals";
    private const string Retired = "retired_goals";

    internal static SavingsGoal DecodeGoal(DurableRecord record)
    {
        var goal = OwnedRecordCodec.Decode<SavingsGoal>(1, record);
        if (record.Revision != 0) { throw new StorageUnavailableException(); }
        try { goal.Validate(); }
        catch (ArgumentException) { throw new StorageUnavailableException(); }
        return goal;
    }

    internal static bool CanCreate(SavingsGoal goal, IReadOnlyCollection<SavingsGoal> active)
    {
        goal.Validate();
        if (active.Contains(goal)) { return false; }
        if (active.Any(item => item.WalletId == goal.WalletId || item.Id == goal.Id))
        {
            throw new StorageConflictException();
        }
        return true;
    }

    // One active goal per wallet, at most 100 wallets per portfolio.
    private static async Task<SavingsGoal[]> ActiveAsync(OwnedRecordTransaction records, string owner)
    {
        var page = await records.ReadPageAsync(Goals, owner);
        var goals = page.Select(row => DecodeGoal(new DurableRecord(row.Revision, row.Payload))).ToArray();
        if (goals.DistinctBy(item => item.Id).Count() != goals.Length ||
            goals.DistinctBy(item => item.WalletId).Count() != goals.Length)
        {
            throw new StorageUnavailableException();
        }
        return goals;
    }

    public Task<SavingsProgress[]> SavingsAsync(string owner, Func<WalletPosition, Task<WalletBalances>> project,
        CancellationToken token) =>
        store.ExecuteAsync([owner], async (records, _) =>
        {
            var goals = await ActiveAsync(records, owner);
            if (goals.Length == 0) { return Array.Empty<SavingsProgress>(); }
            var balances = await project(await WalletPosition.ReadAsync(records, owner));
            try { return goals.Select(goal => goal.Project(balances.Current)).ToArray(); }
            catch (Exception error) when (error is InvalidOperationException or ArgumentException)
            {
                throw new StorageUnavailableException();
            }
        }, token, portfolioOwner: owner);

    public Task<bool> AddGoalAsync(string owner, SavingsGoal goal, CancellationToken token) =>
        store.ExecuteAsync([owner], async (records, _) =>
        {
            goal.Validate();
            var key = goal.Id.ToString("N");
            if (await records.GetAsync(Retired, owner, key) is not null) { throw new StorageConflictException(); }
            if (!CanCreate(goal, await ActiveAsync(records, owner))) { return false; }
            var (wallets, _) = await ReadLockedAsync(records, owner);
            goal.Project(wallets);
            if (!await records.InsertAsync(Goals, owner, key, OwnedRecordCodec.Encode(1, goal)))
            {
                throw new StorageConflictException();
            }
            return true;
        }, token);

    public Task<bool> RetireGoalAsync(string owner, Guid id, CancellationToken token) =>
        store.ExecuteAsync([owner], async (records, _) =>
        {
            var key = id.ToString("N");
            if (await records.GetAsync(Retired, owner, key) is not null) { return false; }
            var current = await records.GetAsync(Goals, owner, key);
            if (current is null) { throw new InvalidOperationException("Goal unavailable."); }
            // Keep only the retired ID to reject delayed creation retries.
            if (DecodeGoal(current).Id != id) { throw new StorageUnavailableException(); }
            if (!await records.InsertAsync(Retired, owner, key, OwnedRecordCodec.Encode(1, id)) ||
                !await records.DeleteAsync(Goals, owner, key, current.Revision))
            {
                throw new StorageConflictException();
            }
            return true;
        }, token);
}
