using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;
using FinancialAssistant.Wallet.Infrastructure;
using Xunit;

namespace FinancialAssistant.Wallet.Tests;

public sealed class LoanTests
{
    private readonly Guid cash = Guid.NewGuid();
    private readonly Guid card = Guid.NewGuid();

    private WalletPosition Position(params LoanReceipt[] receipts)
    {
        var book = new PersonalWallets("owner");
        book.Add(new PersonalWallet(cash, "owner", "Cash", WalletKind.Cash, "UAH", 100m));
        book.Add(new PersonalWallet(card, "owner", "Card", WalletKind.CreditCard, "UAH", -10m, 25m));
        var position = new WalletPosition(book);
        position.IncludeLoans(receipts);
        return position;
    }

    private static LoanReceipt Receipt(LoanTerms terms) => new(Guid.NewGuid(), Guid.NewGuid(), terms, DateTimeOffset.UtcNow);

    private static LoanPreview Preview(WalletPosition position, LoanTerms terms)
    {
        var funds = position.Funded([]);
        return position.PreviewLoan(new WalletBalances(funds, funds), terms);
    }

    [Theory]
    [InlineData("lend", "collect", -1)]
    [InlineData("borrow", "repay", 1)]
    public void PartialAndFinalRepaymentAreOrderIndependent(string direction, string payment, int sign)
    {
        var opening = Receipt(new LoanTerms(direction, cash, "UAH", 20.25m, null, "Peer"));
        var empty = Position();
        var preview = Preview(empty, opening.Terms);
        Assert.Equal(100m + sign * 20.25m, preview.BalanceAfter);
        Assert.Equal(20.25m, preview.OutstandingAfter);
        Assert.Equal(100m, empty.Funded([]).Resolve(cash).Balance);
        Assert.Empty(empty.Loans);

        var part = Receipt(new LoanTerms(payment, card, "UAH", 7.01m, opening.LoanId, null));
        var partial = Position(part, opening);
        Assert.Equal(13.24m, Assert.Single(partial.Loans).Outstanding);
        Assert.Equal(-10m - sign * 7.01m, partial.Funded([]).Resolve(card).Balance);
        var final = Receipt(part.Terms with { Amount = 13.24m, WalletId = cash });
        var last = Preview(partial, final.Terms);
        Assert.Equal(13.24m, last.OutstandingBefore);
        Assert.Equal(0m, last.OutstandingAfter);
        Assert.Throws<ArgumentException>(() => Preview(partial, final.Terms with { Amount = 13.25m }));
        var closed = Position(final, opening, part);
        Assert.Equal(0m, Assert.Single(closed.Loans).Outstanding);
        Assert.Equal(90m, Assert.Single(closed.Funded([]).Totals()).NetBalance);
        Assert.Throws<ArgumentException>(() => Preview(closed, part.Terms));
        Assert.Throws<StorageUnavailableException>(() => Position(opening, part, final, part));
    }

    [Fact]
    public void UsesConfirmedSpendableFundsAndSeparatesCardDebtFromPersonalDebt()
    {
        var position = Position();
        var lend = new LoanTerms("lend", cash, "UAH", 90.01m, null, "Peer");
        var funded = position.Funded([new PurchaseTotal(cash, "UAH", "10.00")]);
        var current = PurchaseBalances.Apply(funded, [new PurchaseTotal(cash, "UAH", "20.00")]);
        var balances = new WalletBalances(funded, current);
        Assert.Equal("insufficient", position.PreviewLoan(balances, lend).State);
        var debit = Preview(position, lend with { WalletId = card, Amount = 16m });
        Assert.Equal("overLimit", debit.State);
        Assert.Equal(16m, debit.AdditionalDebt);
        var credit = Preview(position, lend with { Action = "borrow", WalletId = card });
        Assert.Equal(10m, credit.DebtRepaid);
        Assert.Equal(90.01m, credit.OutstandingAfter);
        Assert.Equal(80.01m, credit.BalanceAfter);
        Assert.Throws<ArgumentException>(() => position.PreviewLoan(balances,
            lend with { Action = "borrow", Amount = 999_999_999_899.99m }));
    }

    [Fact]
    public void RejectsForeignLoanWalletWrongDirectionAndCurrency()
    {
        var opening = Receipt(new LoanTerms("lend", cash, "UAH", 10m, null, "Peer"));
        var payment = new LoanTerms("collect", cash, "UAH", 1m, opening.LoanId, null);
        var position = Position(opening);
        Assert.Throws<InvalidOperationException>(() => Preview(Position(), payment));
        Assert.Throws<InvalidOperationException>(() => Preview(position, payment with { WalletId = Guid.NewGuid() }));
        Assert.Throws<ArgumentException>(() => Preview(position, payment with { Action = "repay" }));
        Assert.Throws<ArgumentException>(() => Preview(position, payment with { Currency = "EUR" }));
        Assert.Throws<StorageUnavailableException>(() => Position(Receipt(payment)));
        Assert.Throws<StorageUnavailableException>(() => Position(opening, opening));
        Assert.Throws<StorageUnavailableException>(() => Position(opening, Receipt(payment with { WalletId = Guid.NewGuid() })));
    }

    [Fact]
    public void ReplayReturnsOnlyTheIdenticalReceipt()
    {
        var terms = new LoanTerms("borrow", cash, "UAH", 20.25m, null, "Peer");
        var receipt = Receipt(terms);
        var durable = new DurableRecord(0, OwnedRecordCodec.Encode(1, receipt));
        var replay = WalletPosition.ReplayLoan(receipt.ConfirmationId, terms, durable);
        Assert.False(replay.Created);
        Assert.Equal(receipt, replay.Receipt);
        Assert.Throws<StorageConflictException>(() => WalletPosition.ReplayLoan(Guid.NewGuid(), terms, durable));
        foreach (var changed in new[] { terms with { Amount = 20m }, terms with { WalletId = card },
            terms with { Counterparty = "Other" }, terms with { Action = "lend" } })
        {
            Assert.Throws<StorageConflictException>(() => WalletPosition.ReplayLoan(receipt.ConfirmationId, changed, durable));
        }
        Assert.Throws<StorageUnavailableException>(() => WalletPosition.DecodeLoan(durable with { Revision = 1 }));
        Assert.Throws<StorageUnavailableException>(() => WalletPosition.DecodeLoan(
            new DurableRecord(0, OwnedRecordCodec.Encode(1, Receipt(terms with { Amount = -1m })))));
    }

    [Fact]
    public void RejectsMalformedTerms()
    {
        var order = new LoanTerms("lend", cash, "UAH", 1m, null, "Peer");
        foreach (var bad in new[]
        {
            order with { Action = "income" }, order with { LoanId = Guid.NewGuid() },
            order with { WalletId = Guid.Empty }, order with { Currency = "XYZ" }, order with { Amount = 0m },
            order with { Amount = 0.001m }, order with { Amount = 1_000_000_000_000m },
            order with { Counterparty = " " }, order with { Counterparty = "A\nB" },
            order with { Counterparty = new string('x', 65) }, order with { Action = "collect", Counterparty = null },
            order with { Action = "repay", LoanId = Guid.NewGuid() }
        })
        {
            Assert.Throws<ArgumentException>(() => bad.Validate());
        }
    }
}
