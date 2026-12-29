using WordStep.Infrastructure.Persistence;
using WordStep.Mobile.Views;

namespace WordStep.Mobile;

public partial class App : Microsoft.Maui.Controls.Application
{
    private readonly AppShell _appShell;
    private readonly DatabaseSeeder _databaseSeeder;
    private Window? _window;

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
        window.Destroying += OnWindowDestroying;
        _window = window;
        return window;
    }

    private async void OnWindowCreated(object? sender, EventArgs e)
    {
        try
        {
            await _databaseSeeder.SeedIfEmptyAsync().ConfigureAwait(true);
        }
        catch
        {
            // Keep startup resilient; repositories/views can surface empty state safely.
        }
    }

    private async void OnWindowStopped(object? sender, EventArgs e)
    {
        GamePage? gamePage = ResolveActiveGamePage();
        if (gamePage is null)
        {
            return;
        }

        try
        {
            await gamePage.SaveOnSleepAsync().ConfigureAwait(true);
        }
        catch
        {
            // Avoid crashing on OS backgrounding.
        }
    }

    private void OnWindowDestroying(object? sender, EventArgs e)
    {
        if (_window is null)
        {
            return;
        }

        _window.Created -= OnWindowCreated;
        _window.Stopped -= OnWindowStopped;
        _window.Destroying -= OnWindowDestroying;
        _window = null;
    }

    private static GamePage? ResolveActiveGamePage()
    {
        Page? current = Shell.Current?.CurrentPage;
        if (current is GamePage direct)
        {
            return direct;
        }

        return current?.Navigation?.NavigationStack.LastOrDefault() as GamePage;
    }
}