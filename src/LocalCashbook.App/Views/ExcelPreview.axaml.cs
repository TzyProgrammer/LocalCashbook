using Avalonia.Controls;

namespace LocalCashbook.App.Views;

/// <summary>The top of a sheet. On the right it is cut off by the edge of the window, just like in Excel.</summary>
public sealed partial class ExcelPreview : UserControl
{
    public ExcelPreview() => InitializeComponent();
}
