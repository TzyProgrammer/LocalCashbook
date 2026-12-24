using CommunityToolkit.Mvvm.ComponentModel;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>A recovery key that is only shown now. Its last group is asked for as proof that it has been written down.</summary>
public sealed partial class NewRecoveryKeyViewModel(string text) : ObservableObject
{
    public string Text { get; } = text;

    public IReadOnlyList<string> Groups { get; } = RecoveryKey.Groups(text);

    [ObservableProperty]
    public partial string LastGroup { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CopyText { get; set; } = CommonStrings.Copy;

    public bool IsWrittenDown => string.Equals(LastGroup.Trim(), Groups[^1], StringComparison.OrdinalIgnoreCase);
}
