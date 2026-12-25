using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

/// <summary>
/// Draws the PDF from the pages on the screen, so the file always looks like the preview. In the fields for the
/// password, Enter goes to the second one first, and then saves.
/// </summary>
public sealed partial class ReportsView : UserControl
{
    private string? _title;

    public ReportsView()
    {
        InitializeComponent();
        PasswordBox.KeyDown += OnPasswordKeyDown;
        RepeatBox.KeyDown += OnPasswordKeyDown;
    }

    protected override async void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is ReportsViewModel viewModel)
        {
            viewModel.PropertyChanged += OnViewModelChanged;
            viewModel.Rejected += OnRejected;
            viewModel.Print = PrintAsync;
            await viewModel.LoadAsync();
        }
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        base.OnUnloaded(e);
        if (DataContext is ReportsViewModel viewModel)
        {
            viewModel.PropertyChanged -= OnViewModelChanged;
            viewModel.Rejected -= OnRejected;
            viewModel.ForgetPassword();
        }
    }

    private Task<byte[]> PrintAsync(string title)
    {
        // The figures have just been read again, and the pages have to show them first.
        UpdateLayout();
        return PdfPrinter.PrintAsync(title, [.. Pages.GetVisualDescendants().OfType<ReportPageView>()]);
    }

    // Another report starts at the top again.
    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is ReportsViewModel viewModel
            && (e.PropertyName == nameof(ReportsViewModel.IsPdf) || (e.PropertyName == nameof(ReportsViewModel.Preview) && viewModel.Preview?.Title != _title)))
        {
            _title = viewModel.Preview?.Title;
            PreviewScroller.ScrollToHome();
        }
    }

    // Selecting the rejected text means the next key press replaces it.
    private void OnRejected(object? sender, ReportField field)
    {
        var box = field == ReportField.Password ? PasswordBox : RepeatBox;
        box.Focus(NavigationMethod.Tab);
        box.SelectAll();
    }

    private void OnPasswordKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not ReportsViewModel viewModel)
        {
            return;
        }

        e.Handled = true;
        if (sender == PasswordBox && viewModel is { Password.Length: > 0, Repeat.Length: 0 })
        {
            RepeatBox.Focus(NavigationMethod.Tab);
        }
        else
        {
            viewModel.SaveCommand.Execute(null);
        }
    }
}
