using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>Where the money went in one period.</summary>
public sealed partial class DashboardViewModel : ObservableObject
{
    private readonly IInsights _insights;
    private readonly TimeProvider _time;

    private int _loads;

    public DashboardViewModel(IInsights insights, TimeProvider time)
    {
        _insights = insights;
        _time = time;
        Period = new PeriodViewModel(time);
        Period.PropertyChanged += OnPeriodChanged;
    }

    public PeriodViewModel Period { get; }

    /// <summary>Empty until the figures have been read for the first time.</summary>
    [ObservableProperty]
    public partial DashboardContent? Content { get; private set; }

    /// <summary>Reads the figures again. Called every time the page appears.</summary>
    public async Task LoadAsync()
    {
        var load = ++_loads;
        try
        {
            var data = await _insights.GetDashboardAsync(Period.Current);

            // While clicking through the months, only the last answer counts.
            if (load == _loads)
            {
                Content = new DashboardContent(data, _time.Today());
            }
        }
        catch (VaultLockedException)
        {
            // Locked while loading: this page is already gone.
        }
    }

    private async void OnPeriodChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PeriodViewModel.Current))
        {
            await LoadAsync();
        }
    }
}
