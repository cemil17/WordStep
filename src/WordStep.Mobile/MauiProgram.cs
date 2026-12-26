using Microsoft.Extensions.Logging;
using WordStep.Application;
using WordStep.Infrastructure;
using WordStep.Mobile.Services;
using WordStep.Mobile.ViewModels;
using WordStep.Mobile.Views;

namespace WordStep.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        string dbPath = Path.Combine(FileSystem.AppDataDirectory, "wordstep.db3");

        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(dbPath);

        builder.Services.AddSingleton<PuzzleSessionService>();
        builder.Services.AddSingleton<AppShell>();

        builder.Services.AddTransient<DashboardViewModel>();
        builder.Services.AddTransient<GameViewModel>();
        builder.Services.AddTransient<SummaryViewModel>();

        builder.Services.AddTransient<DashboardPage>();
        builder.Services.AddTransient<GamePage>();
        builder.Services.AddSingleton<WordStep.Domain.Interfaces.IAppLogger, WordStep.Infrastructure.Services.FileAppLogger>();
        builder.Services.AddTransient<SummaryPage>();
        builder.Services.AddTransient<SavedWordsViewModel>();
        builder.Services.AddTransient<SavedWordsPage>();
        builder.Services.AddSingleton<WordStep.Application.Services.IWordClueProvider, WordStep.Application.Services.WordClueProvider>();
        builder.Services.AddSingleton<WordStep.Infrastructure.Services.ISeedOverlayLoader, WordStep.Infrastructure.Services.SeedOverlayLoader>();

        return builder.Build();
    }
}
