namespace LocalCashbook.Core.Rules;

public static class Clock
{
    /// <summary>The date on the calendar of the computer, which is the only one that matters in a cashbook.</summary>
    public static DateOnly Today(this TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);
        return DateOnly.FromDateTime(time.GetLocalNow().DateTime);
    }
}
