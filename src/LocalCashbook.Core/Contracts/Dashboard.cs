namespace LocalCashbook.Core.Contracts;

/// <summary>Everything the Dashboard shows about one period.</summary>
/// <param name="LastDay">The last day of the period, or today when the period is still running.</param>
/// <param name="Previous">The period before it, or <see langword="null"/> when nothing was recorded then.</param>
/// <param name="Days">Only the days with expenses, oldest first.</param>
/// <param name="Categories">The expenses per category, largest first.</param>
/// <param name="Largest">The five largest expenses.</param>
/// <param name="Wallets">How much was in each wallet at the end of the last day.</param>
/// <param name="Balances">
/// The money in all wallets together, oldest first. A day is only listed when something changed, apart from the
/// first one. For a single month, this starts some months earlier, so there is a trend to see.
/// </param>
/// <param name="Months">Complete calendar months, oldest first. Only the running month ends today.</param>
public sealed record Dashboard(
    Period Period,
    DateOnly LastDay,
    Totals Totals,
    Comparison? Previous,
    IReadOnlyList<DayTotal> Days,
    IReadOnlyList<CategoryTotal> Categories,
    IReadOnlyList<Spending> Largest,
    IReadOnlyList<WalletBalance> Wallets,
    IReadOnlyList<BalancePoint> Balances,
    IReadOnlyList<MonthTotal> Months)
{
    public long Balance => Wallets.Sum(wallet => wallet.Balance);

    /// <summary>The expenses divided by the days that have passed, in whole rupiah.</summary>
    public long AveragePerDay =>
        (long)Math.Round((decimal)Totals.Expense / Period.Until(LastDay).Days, MidpointRounding.AwayFromZero);
}

/// <summary>Income and expenses. Transfers are neither.</summary>
public sealed record Totals(long Income, long Expense)
{
    public long Difference => Income - Expense;

    /// <summary>The part of the income that is left, such as 0.741, or <see langword="null"/> without any income.</summary>
    public decimal? SavingsRate => Income == 0 ? null : (decimal)Difference / Income;
}

public sealed record Comparison(Period Period, Totals Totals);

/// <summary>One expense, together with the name of its category.</summary>
public sealed record Spending(DateOnly Date, long Amount, string Category, string Note)
{
    /// <summary>The note, or the category when nothing was noted.</summary>
    public string Title => Note.Length > 0 ? Note : Category;
}

/// <param name="Largest">The largest expense of that day, which usually explains the total.</param>
public sealed record DayTotal(DateOnly Date, long Expense, Spending Largest);

/// <param name="Before">
/// The expenses in the period before, zero when there were none, or <see langword="null"/> when nothing at all
/// was recorded in that period.
/// </param>
public sealed record CategoryTotal(string Name, long Expense, long? Before);

public sealed record WalletBalance(string Name, long Balance);

/// <param name="Balance">The money at the end of the day.</param>
public sealed record BalancePoint(DateOnly Date, long Balance);

/// <param name="Month">The first day of the month.</param>
public sealed record MonthTotal(DateOnly Month, Totals Totals);
