using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

/// <summary>Enter goes through the fields of the yellow line and saves at the end, just like in the ledger.</summary>
public sealed partial class CatalogView : UserControl
{
    public CatalogView()
    {
        InitializeComponent();
        Tables.AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
    }

    private CatalogViewModel? ViewModel => DataContext as CatalogViewModel;

    protected override async void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (ViewModel is { } viewModel)
        {
            viewModel.FocusRequested += OnFocusRequested;
            await viewModel.LoadAsync();
        }
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        base.OnUnloaded(e);
        if (ViewModel is { } viewModel)
        {
            viewModel.FocusRequested -= OnFocusRequested;
        }
    }

    private IEnumerable<T> PartsOf<T>(CatalogLineViewModel line)
        where T : InputElement =>
        Tables.GetVisualDescendants().OfType<T>().Where(part => part.IsEffectivelyVisible && part.DataContext == line);

    /// <summary>A field when the line is yellow, and the button next to it otherwise.</summary>
    private void OnFocusRequested(object? sender, CatalogFocus request) => Dispatcher.UIThread.Post(() =>
    {
        InputElement? target = request switch
        {
            { Line: null } => AddWalletButton,
            { Line: { IsEditing: false } line } => PartsOf<Button>(line).FirstOrDefault(),
            { Line: var line, Field: CatalogField.Name } => PartsOf<TextBox>(line).FirstOrDefault(),
            { Line: var line } => PartsOf<TextBox>(line).LastOrDefault(),
        };
        target?.Focus(NavigationMethod.Tab);
    });

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (ViewModel is not { } viewModel || e.Source is not Control { DataContext: CatalogLineViewModel { IsEditing: true } line } source)
        {
            return;
        }

        if (e.Key == Key.Enter && source is TextBox)
        {
            e.Handled = true;
            if (PartsOf<TextBox>(line).SkipWhile(box => box != source).Skip(1).FirstOrDefault() is { } next)
            {
                next.Focus(NavigationMethod.Tab);
            }
            else if (viewModel.SaveCommand.CanExecute(null))
            {
                viewModel.SaveCommand.Execute(null);
            }
        }
        else if (e.Key == Key.Escape && source is not ComboBox { IsDropDownOpen: true })
        {
            e.Handled = true;
            viewModel.CancelCommand.Execute(null);
        }
    }
}
