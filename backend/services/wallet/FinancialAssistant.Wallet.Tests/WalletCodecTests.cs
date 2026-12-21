using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;
using FinancialAssistant.Wallet.Infrastructure;
using Xunit;

namespace FinancialAssistant.Wallet.Tests;

public sealed class WalletCodecTests
{
    [Fact]
    public void RoundTripPreservesDefaultCurrencyDebtAndUnknownLimit()
    {
        var wallets = new PersonalWallets("owner");
        wallets.Add(new PersonalWallet(Guid.NewGuid(), "owner", "Cash", WalletKind.Cash, "EUR", 11m));
        var card = new PersonalWallet(Guid.NewGuid(), "owner", "Card", WalletKind.CreditCard, "UAH", -12.34m);
        wallets.Add(card);
        wallets.SetDefault(card.Id);
        var record = new DurableRecord(0, WalletCodec.Encode(wallets));
        var restored = WalletCodec.Decode("owner", record);
        Assert.Equal(wallets.Totals(), restored.Totals());
        Assert.Equal(card.Id, restored.Resolve().Id);
        Assert.Null(restored.Resolve().CreditLimit);
        Assert.Throws<StorageUnavailableException>(() => WalletCodec.Decode("other", record));
    }

    [Fact]
    public void MissingAmountOrInvalidDefaultDoesNotBecomeAZeroBalanceOrSilentFallback()
    {
        var id = Guid.NewGuid();
        var missing = new { id, name = "Cash", kind = 1, currency = "UAH", creditLimit = (decimal?)null };
        var incomplete = OwnedRecordCodec.Encode(1, new { owner = "one", defaultId = id, items = new[] { missing } });
        var cash = new { id, name = "Cash", kind = 1, currency = "UAH", balance = 2m, creditLimit = (decimal?)null };
        var broken = OwnedRecordCodec.Encode(1, new { owner = "one", defaultId = Guid.NewGuid(), items = new[] { cash } });
        foreach (var payload in new[] { incomplete, broken })
        {
            Assert.Throws<StorageUnavailableException>(() => WalletCodec.Decode("one", new DurableRecord(0, payload)));
        }
    }
}
