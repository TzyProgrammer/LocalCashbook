using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

public sealed partial class SettingsView : UserControl
{
    public SettingsView() => InitializeComponent();

    protected override async void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is not SettingsViewModel viewModel)
        {
            return;
        }

        await viewModel.LoadAsync();
        if (viewModel.StartsWithLanguage)
        {
            viewModel.StartsWithLanguage = false;
            UpdateLayout();

            // Neither of them is, when somebody has already gone to another page.
            LanguageChoices.Children.OfType<RadioButton>().FirstOrDefault(choice => choice.IsChecked == true)?.Focus(NavigationMethod.Tab);
        }
    }
}
