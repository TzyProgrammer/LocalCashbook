using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Reporting;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>Shows what a report is going to look like, and saves it for Word or Excel.</summary>
public sealed partial class ReportsViewModel : ObservableObject
{
    private readonly IReports _reports;
    private readonly IFiles _files;
    private readonly TimeProvider _time;

    private int _loads;
    private bool _isSaving;

    public ReportsViewModel(IReports reports, IFiles files, TimeProvider time)
    {
        _reports = reports;
        _files = files;
        _time = time;
        Period = new PeriodViewModel(time);
        Period.PropertyChanged += OnPeriodChanged;
    }

    public PeriodViewModel Period { get; }

    public string PeriodLabel => Period.Mode.Kind switch
    {
        PeriodKind.Month => PeriodStrings.Month,
        PeriodKind.Year => PeriodStrings.Year,
        _ => PeriodStrings.Dates,
    };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsExcel), nameof(SaveText))]
    public partial bool IsWord { get; set; } = true;

    public bool IsExcel
    {
        get => !IsWord;
        set => IsWord = !value;
    }

    public string SaveText => IsWord ? ReportStrings.SaveWord : ReportStrings.SaveExcel;

    /// <summary>Empty until the figures have been read for the first time.</summary>
    [ObservableProperty]
    public partial ReportPreview? Preview { get; private set; }

    /// <summary>The sheet that is shown. The last one has the transactions.</summary>
    [ObservableProperty]
    public partial SheetPreview? Sheet { get; set; }

    [ObservableProperty]
    public partial string Message { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsProblem { get; private set; }

    /// <summary>The file that has just been saved, so it can be opened from here.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSaved))]
    public partial string? SavedPath { get; private set; }

    public bool HasSaved => SavedPath is not null;

    /// <summary>Reads the figures again. Called every time the page appears.</summary>
    public async Task LoadAsync()
    {
        var load = ++_loads;
        try
        {
            var preview = await ReadAsync();

            // While clicking through the months, only the last answer counts.
            if (load == _loads)
            {
                var shown = Sheet?.Name ?? ReportText.Details;
                Preview = preview;
                Sheet = preview.Sheets.Single(sheet => sheet.Name == shown);
            }
        }
        catch (VaultLockedException)
        {
            // Locked while loading: this page is already gone.
        }
    }

    private async Task<ReportPreview> ReadAsync() => new(await _reports.GetAsync(Period.Current), _time.Today());

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task SaveAsync()
    {
        if (_isSaving)
        {
            return;
        }

        _isSaving = true;
        var path = string.Empty;
        try
        {
            var (kind, period) = (IsWord ? FileKind.Word : FileKind.Excel, Period.Current);
            if (await _files.ChooseTargetAsync(kind, ReportText.FileName(period)) is not { } chosen)
            {
                return;
            }

            // The application can lock itself while the window of the operating system is open. Then this gives nothing.
            path = chosen;
            var report = await _reports.GetAsync(period);
            Say(ReportStrings.Saving);
            await (kind == FileKind.Word
                ? _reports.ExportWordAsync(report, new ReportPreview(report, _time.Today()).PrintCharts(), path)
                : _reports.ExportExcelAsync(report, path));
            Say(ReportStrings.Saved(Path.GetFileName(path), Path.GetFileName(Path.GetDirectoryName(path)) is { Length: > 0 } folder ? folder : path));
            SavedPath = path;
        }
        catch (FileInUseException)
        {
            Say(ReportStrings.InUse(Path.GetFileName(path)), isProblem: true);
        }
        catch (IOException)
        {
            Say(ReportStrings.NotWritten, isProblem: true);
        }
        catch (VaultLockedException)
        {
            // Nothing leaves a locked ledger.
        }
        finally
        {
            _isSaving = false;
        }
    }

    [RelayCommand]
    private Task OpenAsync() => SavedPath is { } path ? _files.ShowAsync(path) : Task.CompletedTask;

    private void Say(string message, bool isProblem = false) => (Message, IsProblem, SavedPath) = (message, isProblem, null);

    private async void OnPeriodChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(PeriodViewModel.Mode):
                OnPropertyChanged(nameof(PeriodLabel));
                break;
            case nameof(PeriodViewModel.Current):
                Say(string.Empty);
                await LoadAsync();
                break;
        }
    }

    partial void OnIsWordChanged(bool value) => Say(string.Empty);
}
