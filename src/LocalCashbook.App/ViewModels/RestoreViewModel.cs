using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

public sealed record BackupRow(BackupInfo Backup, string Title, string Count);

public enum RestoreField
{
    Backup,
    Secret,
}

/// <summary>Chooses a backup, and puts it in the place of the ledger, or starts with it on a new computer.</summary>
/// <param name="replacesCurrent">Whether there is a ledger that can still be read. That one is saved first.</param>
public sealed partial class RestoreViewModel(IBackups backups, IFiles files, TimeProvider time, bool replacesCurrent) : DialogViewModel
{
    /// <summary>Raised when the keyboard has to go to a field.</summary>
    public event EventHandler<RestoreField>? FocusRequested;

    public string Text { get; } = replacesCurrent ? $"{RestoreStrings.Text} {RestoreStrings.ReplacesCurrent}" : RestoreStrings.Text;

    public ObservableCollection<BackupRow> Rows { get; } = [];

    [ObservableProperty]
    public partial BackupRow? Selected { get; set; }

    /// <summary>The password or the recovery key from the time of the backup.</summary>
    [ObservableProperty]
    public partial string Secret { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Message), nameof(IsProblem))]
    private partial string? Problem { get; set; }

    public string Message => Problem ?? (IsWorking ? RestoreStrings.Restoring : RestoreStrings.SecretHint);

    public bool IsProblem => Problem is not null;

    public bool IsEmpty => Rows.Count == 0;

    public string ChooseText => IsEmpty ? RestoreStrings.ChooseFirstFile : RestoreStrings.ChooseFile;

    /// <summary>Finds the backups on this computer. Called when the question appears.</summary>
    public async Task LoadAsync()
    {
        foreach (var backup in await backups.ListAsync())
        {
            Rows.Add(CreateRow(backup));
        }

        Selected = Rows.FirstOrDefault();
        OnRowsChanged();
        FocusRequested?.Invoke(this, RestoreField.Backup);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ChooseFileAsync()
    {
        if (await files.ChooseSourceAsync(FileKind.Backup) is not { } path)
        {
            return;
        }

        if (await backups.FindAsync(path) is not { } backup)
        {
            Problem = RestoreStrings.NotABackup(Path.GetFileName(path));
            return;
        }

        var row = Rows.FirstOrDefault(row => row.Backup.Path == path);
        if (row is null)
        {
            row = CreateRow(backup);
            Rows.Insert(0, row);
            OnRowsChanged();
        }

        Selected = row;
        FocusRequested?.Invoke(this, RestoreField.Secret);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task RestoreAsync() => RunOnceAsync(async () =>
    {
        if (Selected is not { Backup: var backup })
        {
            Reject(RestoreStrings.NotChosen, RestoreField.Backup);
            return;
        }

        if (Secret.Length == 0)
        {
            Reject(RestoreStrings.SecretMissing, RestoreField.Secret);
            return;
        }

        try
        {
            switch (await backups.RestoreAsync(backup.Path, Secret))
            {
                case UnlockResult.Success:
                    Close(isDone: true);
                    break;
                case UnlockResult.WrongSecret:
                    Reject(RestoreStrings.WrongSecret, RestoreField.Secret);
                    break;
                case UnlockResult.NewerVersion:
                    Reject(RestoreStrings.NewerVersion, RestoreField.Backup);
                    break;
                default:
                    Reject(RestoreStrings.Damaged, RestoreField.Backup);
                    break;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Reject(RestoreStrings.Failed, RestoreField.Secret);
        }
    });

    private BackupRow CreateRow(BackupInfo backup) =>
        new(backup, RestoreStrings.Describe(backup, time.Today()), LedgerStrings.Count(backup.Transactions));

    private void OnRowsChanged()
    {
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(ChooseText));
    }

    private void Reject(string problem, RestoreField field)
    {
        Problem = problem;
        FocusRequested?.Invoke(this, field);
    }

    partial void OnSelectedChanged(BackupRow? value) => Problem = null;

    partial void OnSecretChanged(string value) => Problem = null;

    protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPropertyChanged(e);
        if (e.PropertyName == nameof(IsWorking))
        {
            OnPropertyChanged(nameof(Message));
        }
    }
}
