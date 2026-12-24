namespace LocalCashbook.Core.Contracts;

/// <summary>The days from the first up to and including the last.</summary>
public sealed record Period(DateOnly From, DateOnly To)
{
    public static Period Everything { get; } = new(DateOnly.MinValue, DateOnly.MaxValue);

    public int Days => To.DayNumber - From.DayNumber + 1;

    public bool IsMonth => this == MonthOf(From);

    public bool IsYear => this == YearOf(From);

    /// <summary>The calendar month that contains a date.</summary>
    public static Period MonthOf(DateOnly date)
    {
        var first = new DateOnly(date.Year, date.Month, 1);
        return new Period(first, first.AddMonths(1).AddDays(-1));
    }

    /// <summary>The calendar year that contains a date.</summary>
    public static Period YearOf(DateOnly date) => new(new DateOnly(date.Year, 1, 1), new DateOnly(date.Year, 12, 31));

    public bool Contains(DateOnly date) => date >= From && date <= To;

    /// <summary>The same days, but none after the given one.</summary>
    public Period Until(DateOnly day) => day < To ? this with { To = day } : this;

    /// <summary>
    /// What this period is compared with. On 18 March, that is 1 to 18 February for this month, and 1 January to
    /// 18 March of last year for this year. A period that is over is compared with a complete one. Any other
    /// stretch is compared with just as many days right before it.
    /// </summary>
    public Period Previous(DateOnly today)
    {
        var isOver = today >= To;
        if (IsMonth)
        {
            var month = MonthOf(From.AddMonths(-1));
            return isOver ? month : month.Until(month.From.AddDays(today.Day - 1));
        }

        if (IsYear)
        {
            var year = YearOf(From.AddYears(-1));
            return isOver ? year : year.Until(today.AddYears(-1));
        }

        return new Period(From.AddDays(-Until(today).Days), From.AddDays(-1));
    }
}
