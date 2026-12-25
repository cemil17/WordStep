using WordStep.Mobile.ViewModels;

namespace WordStep.Mobile.Views;

public partial class SavedWordsPage : ContentPage
{
    private readonly SavedWordsViewModel _viewModel;

    public SavedWordsPage(SavedWordsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            await _viewModel.LoadAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SavedWordsPage.OnAppearing] {ex}");
        }
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        try
        {
            if (Shell.Current is not null)
            {
                await Shell.Current.GoToAsync("..").ConfigureAwait(true);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SavedWordsPage.OnBackClicked] {ex}");
        }
    }
}
