using System.Text.Json;
using FinancialAssistant.Expense.Application;
using FinancialAssistant.Expense.Contracts;
using FinancialAssistant.Expense.Domain;
using FinancialAssistant.Expense.Infrastructure;
using FinancialAssistant.Expense.Infrastructure.Persistence;
using FinancialAssistant.Shared.Persistence;
using Xunit;

namespace FinancialAssistant.Expense.Tests;

public sealed class ExpenseWalletTests
{
    private static ExpenseRecord Purchase(Guid? walletId) =>
        new("purchase", "owner", null, 12.35m, "UAH", "expense.food", "Cafe",
            DateOnly.FromDateTime(DateTime.UtcNow), DateTimeOffset.UtcNow, Origin: ExpenseRecordOrigins.Manual)
        { WalletId = walletId };

    [Fact]
    public void WalletIdRoundTripsOnlyForTheOwnerAndCannotBeEmpty()
    {
        var item = Purchase(Guid.NewGuid());
        var row = new DurableRecord(0, ExpenseRecordSnapshot.Encode(item));
        Assert.Equal(item, ExpenseRecordSnapshot.Decode(row, "owner", item.TransactionId));
        Assert.Throws<StorageUnavailableException>(() => ExpenseRecordSnapshot.Decode(row, "other"));
        Assert.Throws<ArgumentException>(() => ExpenseRecordSnapshot.Encode(Purchase(Guid.Empty)));
    }

    [Fact]
    public async Task UnattributedSnapshotAndOwnerResponseKeepTheLegacyShape()
    {
        var item = Purchase(null);
        var row = new DurableRecord(0, ExpenseRecordSnapshot.Encode(item));
        using var json = JsonDocument.Parse(row.Payload);
        Assert.False(json.RootElement.GetProperty("value").TryGetProperty("walletId", out _));
        var store = new InMemoryExpenseRecordStore();
        await store.CreateAsync(ExpenseRecordSnapshot.Decode(row, item.UserId), default);
        var service = new ExpenseManagementService(store, TimeProvider.System);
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
        var item = Purchase(Guid.NewGuid());
        var store = new InMemoryExpenseRecordStore();
        await store.CreateAsync(item, default);
        var service = new ExpenseManagementService(store, TimeProvider.System);
        var edit = new UpdateExpenseRequest(15m, item.Currency, item.CategoryId, null, item.Date);
        Assert.Null(await service.GetAsync("other", "purchase", default));
        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateAsync("owner", "purchase",
            edit with { Currency = "EUR" }, default));
        foreach (var invalid in new[] { item with { WalletId = null }, item with { WalletId = Guid.NewGuid() },
            item with { Currency = "EUR" } })
        {
            await Assert.ThrowsAsync<ArgumentException>(() => store.ReplaceAsync("owner", "purchase", 0,
                invalid with { Revision = 1 }, default));
        }

        var updated = await service.UpdateAsync("owner", "purchase", edit, default);
        Assert.Equal(15m, updated!.Amount);
        Assert.Equal(item.WalletId, updated.WalletId);
        Assert.Equal(item.WalletId, (await service.ArchiveAsync("owner", "purchase", default))!.WalletId);
        Assert.Equal(item.WalletId, (await service.RestoreAsync("owner", "purchase", default))!.WalletId);
        var current = Assert.Single(store.Records);
        Assert.Equal(3, current.Revision);
        var row = new DurableRecord(current.Revision, ExpenseRecordSnapshot.Encode(current));
        Assert.Equal(current, ExpenseRecordSnapshot.Decode(row, "owner"));
    }
}
