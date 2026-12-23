using Avalonia.Controls;

namespace LocalCashbook.App.Views;

public sealed partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        // On a small laptop screen the normal size does not fit, so the window fills the screen instead.
        // The smallest size has to go as well, or the bottom would end up behind the taskbar.
        if (Screens.ScreenFromWindow(this) is { } screen)
        {
            var available = screen.WorkingArea.Size.ToSize(screen.Scaling);
            var needed = FrameSize ?? ClientSize;
            if (available.Width < needed.Width || available.Height < needed.Height)
            {
                MinWidth = MinHeight = 0;
                WindowState = WindowState.Maximized;
            }
        }
    }
}
