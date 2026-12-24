using System.Windows.Input;

namespace LocalCashbook.App.ViewModels;

/// <summary>A line above the page. It can wait, and it is not in the way of anything.</summary>
/// <param name="Action">What to do about it, if anything can be done right away.</param>
public sealed record Notice(string Text, string DismissText, ICommand Dismiss, string? ActionText = null, ICommand? Action = null, bool IsProblem = false);
