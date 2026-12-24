namespace LocalCashbook.App.ViewModels;

public enum PeriodKind
{
    Month,
    Year,
    Range,
}

/// <summary>A choice for the kind of period that a page is about.</summary>
public sealed record PeriodMode(string Text, PeriodKind Kind)
{
    public static IReadOnlyList<PeriodMode> Choices { get; } =
    [
        new(PeriodStrings.PerMonth, PeriodKind.Month),
        new(PeriodStrings.PerYear, PeriodKind.Year),
        new(PeriodStrings.AnyRange, PeriodKind.Range),
    ];
}
