using FinancialAssistant.Shared.Persistence;

namespace FinancialAssistant.Wallet.Infrastructure;

public sealed record WalletReminder(long Version, bool Enabled, DateOnly? HiddenOn)
{
    internal static WalletReminder Off { get; } = new(0, false, null);

    public bool Visible(DateOnly today) => Enabled && HiddenOn != today;

    internal WalletReminder Change(long version, string action, DateOnly asOf, DateOnly today)
    {
        if (version < 0 || asOf == default) { throw new ArgumentException("Missing reminder version or date."); }
        if (version != Version || asOf != today) { throw new StorageConflictException(); }
        var next = checked(Version + 1);
        return action switch
        {
            "enable" when !Enabled => new(next, true, null),
            "disable" when Enabled => new(next, false, null),
            "dismiss" when Visible(today) => new(next, true, today),
            _ => throw new ArgumentException("Invalid reminder action.")
        };
    }
}

public sealed partial class PostgresWalletStore
{
    private const string Reminders = "daily_reminder";

    private static async Task<WalletReminder> ReadReminderAsync(OwnedRecordTransaction records, string owner)
    {
        var record = await records.GetAsync(Reminders, owner, Record);
        if (record is null) { return WalletReminder.Off; }
        var value = OwnedRecordCodec.Decode<WalletReminder>(1, record);
        if (value.Version <= 0 || value.Version - 1 != record.Revision || (!value.Enabled && value.HiddenOn.HasValue))
        {
            throw new StorageUnavailableException();
        }
        return value;
    }

    public Task<long> ChangeReminderAsync(string owner, long version, string action, DateOnly asOf, CancellationToken token) =>
        store.ExecuteAsync([owner], async (records, _) =>
        {
            var current = await ReadReminderAsync(records, owner);
            var next = current.Change(version, action, asOf, DateOnly.FromDateTime(DateTime.UtcNow));
            var payload = OwnedRecordCodec.Encode(1, next);
            var saved = current.Version == 0
                ? await records.InsertAsync(Reminders, owner, Record, payload)
                : await records.ReplaceAsync(Reminders, owner, Record, current.Version - 1, payload);
            if (!saved) { throw new StorageConflictException(); }
            return next.Version;
        }, token);
}
