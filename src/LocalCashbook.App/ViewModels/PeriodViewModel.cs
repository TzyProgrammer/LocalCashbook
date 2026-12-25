using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>Chooses a month, a year, or any other stretch of days. It never goes into the future.</summary>
public sealed partial class PeriodViewModel : ObservableObject
{
    private readonly TimeProvider _time;

    public PeriodViewModel(TimeProvider time)
    {
        _time = time;
        Current = Period.MonthOf(time.Today());
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text), nameof(IsLatest))]
    public partial Period Current { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text), nameof(IsRange))]
    public partial PeriodMode Mode { get; set; } = PeriodMode.Choices[0];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FromDate))]
    public partial string FromInput { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToDate))]
    public partial string ToInput { get; set; } = string.Empty;

    /// <summary>The first day as it is read, or <see langword="null"/> when it cannot be.</summary>
    public DateOnly? FromDate => DateText.Parse(FromInput, Current.From, Today);

    public DateOnly? ToDate => DateText.Parse(ToInput, Current.To, Today);

    public DateOnly Today => _time.Today();

    [ObservableProperty]
    public partial string? Problem { get; private set; }

    public bool IsRange => Mode.Kind == PeriodKind.Range;

    /// <summary>
    /// Whether only the future comes next. The button for it stays enabled, because a button that gets disabled
    /// loses the keyboard.
    /// </summary>
    public bool IsLatest => Current.To >= _time.Today();

    /// <summary>Maret 2027, or only 2027.</summary>
    public string Text => Mode.Kind == PeriodKind.Year ? DateText.Year(Current.From) : DateText.Month(Current.From);

    [RelayCommand]
    private void Previous() => Move(-1);

    [RelayCommand]
    private void Next()
    {
        if (!IsLatest)
        {
            Move(1);
        }
    }

    /// <summary>Uses the dates that were typed, or explains what is wrong with them.</summary>
    [RelayCommand]
    private void ApplyRange()
    {
        var (from, to) = (FromDate, ToDate);
        Problem = (from, to) switch
        {
            (null, _) or (_, null) => PeriodStrings.Unreadable,
            ({ } first, _) when first > Today => PeriodStrings.NotYet(first),
            ({ } first, { } last) when last < first => PeriodStrings.Reversed(first, last),
            _ => null,
        };

        if (Problem is null)
        {
            Current = new Period(from!.Value, to!.Value);
            WriteRange();
        }
    }

    /// <summary>Uses a day from the calendar. The last day never stays before the first one.</summary>
    [RelayCommand]
    private void PickFrom(DateOnly date)
    {
        FromInput = DateText.Compact(date);
        if (ToDate is null || ToDate < date)
        {
            ToInput = FromInput;
        }

        ApplyRange();
    }

    /// <inheritdoc cref="PickFrom"/>
    [RelayCommand]
    private void PickTo(DateOnly date)
    {
        ToInput = DateText.Compact(date);
        if (FromDate is null || FromDate > date)
        {
            FromInput = ToInput;
        }

        ApplyRange();
    }

    private void Move(int step) =>
        Current = Mode.Kind == PeriodKind.Year ? Period.YearOf(Current.From.AddYears(step)) : Period.MonthOf(Current.From.AddMonths(step));

    partial void OnModeChanged(PeriodMode value)
    {
        var today = _time.Today();
        var last = Current.Until(today).To;
        Current = value.Kind switch
        {
            PeriodKind.Month => Period.MonthOf(last),
            PeriodKind.Year => Period.YearOf(last),
            _ => Current.Until(today),
        };
        Problem = null;
        WriteRange();
    }

    /// <summary>Shows how the dates were read, so 1/2 becomes 1 Feb 27.</summary>
    private void WriteRange() => (FromInput, ToInput) = (DateText.Compact(Current.From), DateText.Compact(Current.To));
}
