using CommunityToolkit.Mvvm.ComponentModel;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>One line in the ledger, with every column as text.</summary>
public sealed partial class LedgerRowViewModel(Entry entry, string dateText, string category, string wallet, long balance) : ObservableObject
{
    public Entry Entry { get; } = entry;

    /// <summary>Empty when the line above has the same date.</summary>
    public string DateText { get; } = dateText;

    public string Category { get; } = category;

    public string Note { get; } = entry.Type == EntryType.Transfer ? LedgerStrings.TransferNote(entry.Note, entry.Amount) : entry.Note;

    public string Wallet { get; } = wallet;

    /// <summary>The two wallets of a transfer continue into the column for income, which it leaves empty.</summary>
    public int WalletSpan => Entry.Type == EntryType.Transfer ? 2 : 1;

    public string Income { get; } = entry.Type == EntryType.Income ? AmountText.Format(entry.Amount) : string.Empty;

    public string Expense { get; } = entry.Type == EntryType.Expense ? AmountText.Format(entry.Amount) : string.Empty;

    public string Balance { get; } = AmountText.Format(balance);

    /// <summary>The note, or something else that says what this is when there is no note.</summary>
    public string Title => Entry.Note.Length > 0 ? Entry.Note : Entry.Type == EntryType.Transfer ? Wallet : Category;

    /// <summary>The whole line, for a screen reader.</summary>
    public string Description => $"{Core.Rules.DateText.DayAndMonth(Entry.Date)}, {Category}, {Title}, {Wallet}, {CommonStrings.Rupiah(Entry.Amount)}";

    /// <summary>Whether this line is being changed in the yellow line.</summary>
    [ObservableProperty]
    public partial bool IsEdited { get; set; }
}
