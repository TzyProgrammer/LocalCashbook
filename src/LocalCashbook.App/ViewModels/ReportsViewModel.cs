using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Reporting;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

public enum ReportField
{
    Password,
    Repeat,
}

/// <summary>Shows what a report is going to look like, and saves it as a PDF or for Excel, with or without a password.</summary>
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

    /// <summary>Raised when the text in a field has to be typed again.</summary>
    public event EventHandler<ReportField>? Rejected;

    /// <summary>Draws the pages that are on the screen into a PDF. Only the view can do that.</summary>
    public Func<string, Task<byte[]>>? Print { get; set; }

    public PeriodViewModel Period { get; }

    public string PeriodLabel => Period.Mode.Kind switch
    {
        PeriodKind.Month => PeriodStrings.Month,
        PeriodKind.Year => PeriodStrings.Year,
        _ => PeriodStrings.Dates,
    };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsExcel), nameof(SaveText))]
    public partial bool IsPdf { get; set; } = true;

    public bool IsExcel
    {
        get => !IsPdf;
        set => IsPdf = !value;
    }

    public string SaveText => IsPdf ? ReportStrings.SavePdf : ReportStrings.SaveExcel;

    /// <summary>Whether the file gets a password.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LockState), nameof(LockText))]
    public partial bool IsLocked { get; set; }

    public string LockState => IsLocked ? SettingsStrings.On : SettingsStrings.Off;

    public string LockText => IsLocked ? ReportStrings.Locked : ReportStrings.NotLocked;

    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Repeat { get; set; } = string.Empty;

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

    private (string Problem, ReportField Field)? Mistake => this switch
    {
        { IsLocked: false } => null,
        { Password.Length: < PasswordRules.MinimumReportLength } => (ReportStrings.PasswordTooShort, ReportField.Password),
        _ when Password != Repeat => (CommonStrings.PasswordsDiffer, ReportField.Repeat),
        _ => null,
    };

    /// <summary>Reads the figures again. Called every time the page appears.</summary>
    public async Task LoadAsync()
    {
        try
        {
            await ReadAsync();
        }
        catch (VaultLockedException)
        {
            // Locked while loading: this page is already gone.
        }
    }

    /// <summary>A password only stays here for as long as it takes to make the files.</summary>
    public void ForgetPassword() => Password = Repeat = string.Empty;

    private async Task ReadAsync()
    {
        var load = ++_loads;
        var preview = new ReportPreview(await _reports.GetAsync(Period.Current), _time.Today());

        // While clicking through the months, only the last answer counts.
        if (load == _loads)
        {
            var shown = Sheet?.Name ?? ReportText.Details;
            Preview = preview;

            // The names follow the language, and that can change while the figures are being read.
            Sheet = preview.Sheets.FirstOrDefault(sheet => sheet.Name == shown) ?? preview.Sheets[^1];
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task SaveAsync()
    {
        if (_isSaving)
        {
            return;
        }

        if (Mistake is { } mistake)
        {
            Say(mistake.Problem, isProblem: true);
            Rejected?.Invoke(this, mistake.Field);
            return;
        }

        _isSaving = true;
        var path = string.Empty;
        try
        {
            var (kind, password) = (IsPdf ? FileKind.Pdf : FileKind.Excel, IsLocked ? Password : null);
            if (await _files.ChooseTargetAsync(kind, ReportText.FileName(Period.Current)) is not { } chosen)
            {
                return;
            }

            // The application can lock itself while the window of the operating system is open. Then this gives nothing.
            path = chosen;
            await ReadAsync();
            Say(ReportStrings.Saving);
            await (kind == FileKind.Pdf
                ? _reports.ExportPdfAsync(await Print!(Preview!.Title), path, password)
                : _reports.ExportExcelAsync(Preview!.Report, path, password));
            var folder = Path.GetFileName(Path.GetDirectoryName(path)) is { Length: > 0 } name ? name : path;
            Say(ReportStrings.Saved(Path.GetFileName(path), folder, isLocked: password is not null));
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

    // What was said was about another file, and an explanation disappears as soon as the owner starts fixing the problem.
    partial void OnIsPdfChanged(bool value) => Say(string.Empty);

    partial void OnIsLockedChanged(bool value) => Say(string.Empty);

    partial void OnPasswordChanged(string value) => Say(string.Empty);

    partial void OnRepeatChanged(string value) => Say(string.Empty);
}
