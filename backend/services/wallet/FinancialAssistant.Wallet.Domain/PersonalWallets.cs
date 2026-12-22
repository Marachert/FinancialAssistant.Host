namespace FinancialAssistant.Wallet.Domain;

public sealed record WalletTotals(string Currency, decimal OwnFunds, decimal CreditDebt)
{
    public decimal NetBalance => OwnFunds - CreditDebt;
}

public sealed record TransferPreview(Guid SourceId, Guid DestinationId, decimal Amount, string Currency,
    ExpenseProjection Source, IncomeProjection Destination);

public sealed class PersonalWallets
{
    private readonly Dictionary<Guid, PersonalWallet> wallets = new();

    public PersonalWallets(string ownerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        OwnerId = ownerId;
    }

    public string OwnerId { get; }
    public Guid? DefaultWalletId { get; private set; }
    public IReadOnlyCollection<PersonalWallet> Items => wallets.Values;

    public void Add(PersonalWallet wallet)
    {
        ArgumentNullException.ThrowIfNull(wallet);
        if (!string.Equals(wallet.OwnerId, OwnerId, StringComparison.Ordinal))
        {
            throw new ArgumentException("Wallet owner does not match.", nameof(wallet));
        }

        if (!wallets.TryAdd(wallet.Id, wallet))
        {
            throw new ArgumentException("Duplicate wallet.", nameof(wallet));
        }

        DefaultWalletId ??= wallet.Id;
    }

    public void SetDefault(Guid id) => DefaultWalletId = Resolve(id).Id;

    public PersonalWallet Resolve(Guid? selectedId = null)
    {
        if ((selectedId ?? DefaultWalletId) is not Guid id || !wallets.TryGetValue(id, out var wallet))
        {
            throw new InvalidOperationException("Wallet unavailable.");
        }

        return wallet;
    }

    // Project both legs from one owner snapshot. This creates no income or expense records.
    public TransferPreview PreviewTransfer(Guid sourceId, Guid destinationId, decimal amount, string currency)
    {
        if (sourceId == destinationId)
        {
            throw new ArgumentException("Transfer wallets must differ.", nameof(destinationId));
        }

        var source = Resolve(sourceId);
        var destination = Resolve(destinationId);
        return new TransferPreview(sourceId, destinationId, amount, currency,
            source.PreviewExpense(amount, currency), destination.PreviewIncome(amount, currency));
    }

    public IReadOnlyList<WalletTotals> Totals() => wallets.Values
        .GroupBy(wallet => wallet.Currency, StringComparer.Ordinal)
        .OrderBy(group => group.Key, StringComparer.Ordinal)
        .Select(group => new WalletTotals(group.Key,
            group.Sum(wallet => wallet.OwnFunds), group.Sum(wallet => wallet.CreditDebt)))
        .ToArray();
}
