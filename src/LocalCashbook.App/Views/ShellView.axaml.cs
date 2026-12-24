using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

/// <summary>
/// Scrolls the page with Page Up and Page Down, and gives the keyboard back to it after a question has been answered.
/// </summary>
public sealed partial class ShellView : UserControl
{
    private IInputElement? _focusedBefore;

    public ShellView()
    {
        InitializeComponent();
        Pages.AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        DataContextChanged += (_, _) =>
        {
            if (DataContext is ShellViewModel shell)
            {
                shell.PropertyChanged += OnShellChanged;
            }
        };
    }

    protected override async void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is ShellViewModel shell)
        {
            await shell.LoadAsync();
        }
    }

    // Works from anywhere, also from the menu, because there may be nothing else on the page that takes the keyboard.
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.PageUp or Key.PageDown
            && Pages.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault(scroller => scroller.Classes.Contains("page")) is { } page)
        {
            e.Handled = true;
            if (e.Key == Key.PageUp)
            {
                page.PageUp();
            }
            else
            {
                page.PageDown();
            }
        }
    }

    private void OnShellChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ShellViewModel.Dialog) || sender is not ShellViewModel shell)
        {
            return;
        }

        if (shell.Dialog is not null)
        {
            _focusedBefore = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
        }
        else
        {
            // A page that has something else in mind for the keyboard asks for it later, and wins.
            var element = _focusedBefore;
            _focusedBefore = null;
            Dispatcher.UIThread.Post(() => element?.Focus(), DispatcherPriority.Send);
        }
    }
}
