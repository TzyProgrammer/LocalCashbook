using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

/// <summary>Connects the keyboard to the ledger. What each key means is decided in the view model.</summary>
public sealed partial class LedgerView : UserControl
{
    public LedgerView()
    {
        InitializeComponent();

        // Before the fields themselves see the key, because a text box keeps the arrow keys to itself.
        DraftLine.AddHandler(KeyDownEvent, OnDraftKeyDown, RoutingStrategies.Tunnel);
        RowsList.AddHandler(KeyDownEvent, OnRowsKeyDown, RoutingStrategies.Tunnel);
        SearchBox.AddHandler(KeyDownEvent, OnSearchKeyDown, RoutingStrategies.Tunnel);

        foreach (var box in new[] { DateBox, IncomeBox, ExpenseBox, TransferAmountBox, FeeBox })
        {
            SelectOnFirstClick(box);
        }

        DateBox.LostFocus += (_, _) => ViewModel?.Draft.TidyDate();
        CategoryBox.LostFocus += OnCategoryLostFocus;
        SuggestionList.AddHandler(PointerReleasedEvent, OnSuggestionPicked, RoutingStrategies.Bubble, handledEventsToo: true);
        RowsList.AddHandler(GotFocusEvent, OnRowGotFocus);
        RowsList.DoubleTapped += OnRowDoubleTapped;
    }

    private LedgerViewModel? ViewModel => DataContext as LedgerViewModel;

    protected override async void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (ViewModel is { } viewModel)
        {
            viewModel.FocusRequested += OnFocusRequested;
            viewModel.RowSaved += OnRowSaved;
            await viewModel.LoadAsync();
        }
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        base.OnUnloaded(e);
        if (ViewModel is { } viewModel)
        {
            viewModel.FocusRequested -= OnFocusRequested;
            viewModel.RowSaved -= OnRowSaved;
        }
    }

    /// <summary>A new date or amount nearly always replaces the old one, so a click selects all of it.</summary>
    private static void SelectOnFirstClick(TextBox box)
    {
        var isFirst = false;
        box.GotFocus += (_, e) => isFirst = e.NavigationMethod == NavigationMethod.Pointer;
        box.AddHandler(PointerReleasedEvent, SelectAll, handledEventsToo: true);

        void SelectAll(object? sender, PointerReleasedEventArgs e)
        {
            // Not after dragging, because then the selection was made on purpose.
            if (isFirst && box.SelectionStart == box.SelectionEnd)
            {
                box.SelectAll();
            }

            isFirst = false;
        }
    }

    private TextBox BoxOf(LedgerField field) => field switch
    {
        LedgerField.Date => DateBox,
        LedgerField.Category => CategoryBox,
        LedgerField.Note => NoteBox,
        LedgerField.Income => IncomeBox,
        LedgerField.Expense => ExpenseBox,
        LedgerField.TransferAmount => TransferAmountBox,
        LedgerField.Fee => FeeBox,
        _ => SearchBox,
    };

    // A field that was hidden a moment ago only accepts the focus after it has become visible.
    private void OnFocusRequested(object? sender, LedgerField field) => Dispatcher.UIThread.Post(() =>
    {
        var box = BoxOf(field);
        box.Focus();
        box.SelectAll();
    });

    private void OnRowSaved(object? sender, LedgerRowViewModel row) => RowsList.ScrollIntoView(row);

    private async void OnDraftKeyDown(object? sender, KeyEventArgs e)
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        var draft = viewModel.Draft;
        switch (e.Key)
        {
            case Key.Enter when FieldOf(e.Source) is { } field:
                e.Handled = true;
                await viewModel.ContinueFromAsync(field);
                break;
            case Key.Down or Key.Up when e.Source == CategoryBox:
                e.Handled = true;
                draft.MoveSuggestion(e.Key == Key.Down ? 1 : -1);
                break;
            case Key.Z when e.KeyModifiers == KeyModifiers.Control && viewModel.UndoCommand.CanExecute(null):
                // Right after saving, there is no typing to undo yet, so this can only mean the transaction.
                e.Handled = true;
                viewModel.UndoCommand.Execute(null);
                break;
            case Key.Escape when draft.IsChoosing:
                e.Handled = true;
                draft.IsChoosing = false;
                break;
            case Key.Escape when !WalletBox.IsDropDownOpen && !RouteBox.IsDropDownOpen:
                e.Handled = true;
                viewModel.StartEntryCommand.Execute(null);
                break;
        }
    }

    /// <summary>The wallet comes after the note, so Enter goes on to the amount from there as well.</summary>
    private LedgerField? FieldOf(object? source) => source switch
    {
        _ when source == DateBox => LedgerField.Date,
        _ when source == CategoryBox => LedgerField.Category,
        _ when source == NoteBox => LedgerField.Note,
        _ when source == IncomeBox => LedgerField.Income,
        _ when source == ExpenseBox => LedgerField.Expense,
        _ when source == TransferAmountBox => LedgerField.TransferAmount,
        _ when source == FeeBox => LedgerField.Fee,
        ComboBox { IsDropDownOpen: false } => source == WalletBox ? LedgerField.Note : LedgerField.TransferAmount,
        _ => null,
    };

    private void OnRowsKeyDown(object? sender, KeyEventArgs e)
    {
        var command = e.Key switch
        {
            Key.Enter => ViewModel?.EditCommand,
            Key.Delete => ViewModel?.DeleteCommand,
            Key.Escape => ViewModel?.StartEntryCommand,
            _ => (System.Windows.Input.ICommand?)null,
        };

        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
            e.Handled = true;
        }
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && ViewModel is { } viewModel)
        {
            viewModel.ClearSearchCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key is Key.Enter or Key.Down && RowsList.ItemCount > 0)
        {
            RowsList.ScrollIntoView(0);
            RowsList.SelectedIndex = 0;
            RowsList.ContainerFromIndex(0)?.Focus();
            e.Handled = true;
        }
    }

    // With the keyboard, the line that has the focus is also the one that Enter and Delete are about.
    private void OnRowGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional
            && e.Source is Control { DataContext: LedgerRowViewModel row }
            && ViewModel is { } viewModel)
        {
            viewModel.SelectedRow = row;
        }
    }

    // The second click of a double click has just taken the selection away again.
    private void OnRowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Control { DataContext: LedgerRowViewModel row } && ViewModel is { } viewModel)
        {
            viewModel.SelectedRow = row;
            viewModel.EditCommand.Execute(null);
        }
    }

    // Leaving the field with Tab or the mouse completes the name, just like Enter does.
    private void OnCategoryLostFocus(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.Draft is { } draft)
        {
            if (draft.CategoryInput.Trim().Length > 0)
            {
                draft.CompleteCategory();
            }

            draft.IsChoosing = false;
        }
    }

    private void OnSuggestionPicked(object? sender, PointerReleasedEventArgs e)
    {
        if (e.Source is Control { DataContext: string category } && ViewModel is { } viewModel)
        {
            viewModel.Draft.Choose(category);
            OnFocusRequested(this, LedgerField.Note);
        }
    }
}
