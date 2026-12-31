using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;

namespace FinancialAssistant.Wallet.Infrastructure;

public sealed record DailySpending(DateOnly AsOf, bool CoversWeek, int ActiveDays, decimal Week, decimal SpentToday,
    decimal Saved, decimal Borrowed, decimal Committed, decimal Available, decimal? Average, decimal? Remaining)
{
    internal static DailySpending? Calculate(DateOnly today, WalletTotals totals, IEnumerable<PurchaseTotal> purchases,
        decimal saved, decimal borrowed, decimal committed = 0m)
    {
        var start = today.AddDays(-7);
        var days = new Dictionary<DateOnly, decimal>();
        var coversWeek = false;
        foreach (var purchase in purchases.Where(item => item.Currency == totals.Currency))
        {
            // During a rolling update or UTC rollover keep the balance, not a partial estimate.
            if (purchase.Window is not { Days: { Length: <= 8 } } window || window.AsOf != today) { return null; }
            var seen = new HashSet<DateOnly>();
            decimal subtotal = 0;
            foreach (var day in window.Days)
            {
                if (day is null || day.Date < start || day.Date > today || !seen.Add(day.Date))
                {
                    throw new StorageUnavailableException();
                }
                var amount = PurchaseBalances.ParseAmount(day.Amount);
                subtotal += amount;
                days[day.Date] = days.GetValueOrDefault(day.Date) + amount;
            }
            if (subtotal > PurchaseBalances.ParseAmount(purchase.Amount)) { throw new StorageUnavailableException(); }
            coversWeek |= window.CoversWeek;
        }

        days.Remove(today, out var spentToday);
        var week = days.Values.Sum();
        var available = Math.Max(0m, totals.NetBalance - saved - borrowed - committed);
        decimal? average = coversWeek && days.Count >= 3 ? decimal.Floor(week * 100m / 7m) / 100m : null;
        // Today's purchases already reduced the wallet balance. Deduct them only from the pace.
        decimal? remaining = average is decimal pace ? Math.Min(available, Math.Max(0m, pace - spentToday)) : null;
        return new(today, coversWeek, days.Count, week, spentToday, saved, borrowed, committed, available, average, remaining);
    }
}

public sealed record WalletOverview(PersonalWallets Wallets, IReadOnlyDictionary<string, DailySpending?> Daily, PlannedBill[] Bills)
{
    public WalletReminder Reminder { get; init; } = WalletReminder.Off;
    public IReadOnlyDictionary<string, WeeklyPlan> Plans { get; init; } = new Dictionary<string, WeeklyPlan>();

    internal static WalletOverview Create(WalletBalances balances, IReadOnlyCollection<PersonalLoan> loans,
        SavingsGoal[] goals, DateOnly today, params PlannedBill[] bills)
    {
        var wallets = balances.Current;
        var daily = new Dictionary<string, DailySpending?>();
        foreach (var totals in wallets.Totals())
        {
            decimal saved;
            try
            {
                saved = goals.Where(goal => goal.Currency == totals.Currency).Sum(goal => goal.Project(wallets).Saved);
            }
            catch (Exception error) when (error is ArgumentException or InvalidOperationException)
            {
                throw new StorageUnavailableException();
            }
            var borrowed = loans.Where(loan => loan.Currency == totals.Currency && loan.Direction == "borrow")
                .Sum(loan => loan.Outstanding);
            // A due date is not evidence of payment. Keep overdue bills until explicitly released.
            var committed = bills.Where(bill => bill.Currency == totals.Currency).Sum(bill => bill.Amount);
            daily.Add(totals.Currency, DailySpending.Calculate(today, totals, balances.Purchases, saved, borrowed, committed));
        }
        return new(wallets, daily, bills);
    }
}
