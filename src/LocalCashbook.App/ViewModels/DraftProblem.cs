namespace LocalCashbook.App.ViewModels;

/// <summary>Why the yellow line cannot be saved yet, and where to repair it.</summary>
public sealed record DraftProblem(string Text, LedgerField Field);
