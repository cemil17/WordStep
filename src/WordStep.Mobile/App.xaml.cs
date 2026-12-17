using WordStep.Infrastructure.Persistence;
using WordStep.Mobile.Views;

namespace WordStep.Mobile;

public partial class App : Microsoft.Maui.Controls.Application
{
    private readonly AppShell _appShell;
    private readonly DatabaseSeeder _databaseSeeder;

    public App(AppShell appShell, DatabaseSeeder databaseSeeder)
    {
        InitializeComponent();
        _appShell = appShell;
        _databaseSeeder = databaseSeeder;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        Window window = new(_appShell);
        window.Created += OnWindowCreated;
        window.Stopped += OnWindowStopped;
        return window;
    }

    private void OnWindowCreated(object? sender, EventArgs e)
    {
        _ = _databaseSeeder.SeedIfEmptyAsync();
    }

    private void OnWindowStopped(object? sender, EventArgs e)
    {
        if (Shell.Current?.CurrentPage is GamePage gamePage)
        {
            _ = gamePage.SaveOnSleepAsync();
        }
    }
}
