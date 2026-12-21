using System.Text.Json;
using FinancialAssistant.Income.Application;
using FinancialAssistant.Income.Contracts;
using FinancialAssistant.Income.Domain;
using FinancialAssistant.Income.Infrastructure;
using FinancialAssistant.Income.Infrastructure.Persistence;
using FinancialAssistant.Shared.Persistence;
using Xunit;

namespace FinancialAssistant.Income.Tests;

public sealed class IncomeWalletTests
{
    private static IncomeRecord Deposit(Guid? walletId) =>
        new("deposit", "owner", null, 12.35m, "UAH", "income.salary", "Employer",
            DateOnly.FromDateTime(DateTime.UtcNow), DateTimeOffset.UtcNow, Origin: IncomeRecordOrigins.Manual)
        { WalletId = walletId };

    [Fact]
    public void WalletIdRoundTripsOnlyForTheOwnerAndCannotBeEmpty()
    {
        var item = Deposit(Guid.NewGuid());
        var row = new DurableRecord(0, IncomeRecordSnapshot.Encode(item));
        Assert.Equal(item, IncomeRecordSnapshot.Decode(row, "owner", item.TransactionId));
        Assert.Throws<StorageUnavailableException>(() => IncomeRecordSnapshot.Decode(row, "other"));
        Assert.Throws<ArgumentException>(() => IncomeRecordSnapshot.Encode(Deposit(Guid.Empty)));
    }

    [Fact]
    public async Task UnattributedSnapshotAndOwnerResponseKeepTheLegacyShape()
    {
        var item = Deposit(null);
        var row = new DurableRecord(0, IncomeRecordSnapshot.Encode(item));
        using var json = JsonDocument.Parse(row.Payload);
        Assert.False(json.RootElement.GetProperty("value").TryGetProperty("walletId", out _));
        var store = new InMemoryIncomeRecordStore();
        await store.CreateAsync(IncomeRecordSnapshot.Decode(row, item.UserId), default);
        var service = new IncomeManagementService(store, TimeProvider.System);
        var legacy = await service.GetAsync(item.UserId, item.TransactionId, default);
        Assert.NotNull(legacy);
        Assert.Null(legacy.WalletId);
        Assert.DoesNotContain("WalletId", JsonSerializer.Serialize(legacy));
        await Assert.ThrowsAsync<ArgumentException>(() => store.ReplaceAsync(item.UserId, item.TransactionId, 0,
            item with { Revision = 1, WalletId = Guid.NewGuid() }, default));
    }

    [Fact]
    public async Task CorrectionsAndLifecycleKeepTheOriginalWalletAndCurrency()
    {
        var item = Deposit(Guid.NewGuid());
        var store = new InMemoryIncomeRecordStore();
        await store.CreateAsync(item, default);
        var service = new IncomeManagementService(store, TimeProvider.System);
        var edit = new UpdateIncomeRequest(15m, item.Currency, item.CategoryId, null, item.Date);
        Assert.Null(await service.GetAsync("other", "deposit", default));
        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateAsync("owner", "deposit",
            edit with { Currency = "EUR" }, default));
        foreach (var invalid in new[] { item with { WalletId = null }, item with { WalletId = Guid.NewGuid() },
            item with { Currency = "EUR" } })
        {
            await Assert.ThrowsAsync<ArgumentException>(() => store.ReplaceAsync("owner", "deposit", 0,
                invalid with { Revision = 1 }, default));
        }

        var updated = await service.UpdateAsync("owner", "deposit", edit, default);
        Assert.Equal(15m, updated!.Amount);
        Assert.Equal(item.WalletId, updated.WalletId);
        Assert.Equal(item.WalletId, (await service.ArchiveAsync("owner", "deposit", default))!.WalletId);
        Assert.Equal(item.WalletId, (await service.RestoreAsync("owner", "deposit", default))!.WalletId);
        var current = Assert.Single(store.Records);
        Assert.Equal(3, current.Revision);
        var row = new DurableRecord(current.Revision, IncomeRecordSnapshot.Encode(current));
        Assert.Equal(current, IncomeRecordSnapshot.Decode(row, "owner"));
    }
}
