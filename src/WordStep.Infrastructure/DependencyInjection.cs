using Microsoft.Extensions.DependencyInjection;
using WordStep.Domain.Interfaces;
using WordStep.Infrastructure.Persistence;
using WordStep.Infrastructure.Repositories;
using WordStep.Infrastructure.Services;

namespace WordStep.Infrastructure;

/// <summary>
/// Registers Infrastructure layer persistence, seeding, and platform services.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string databasePath)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        services.AddSingleton(_ => new WordStepDbContext(databasePath));
        services.AddSingleton<IWordRepository, SqliteWordRepository>();
        services.AddSingleton<IProgressRepository, SqliteProgressRepository>();
        services.AddSingleton<IPuzzleStateRepository, SqlitePuzzleStateRepository>();
        services.AddSingleton<DatabaseSeeder>();
        services.AddSingleton<IAudioPronunciationService, MauiAudioPronunciationService>();
        services.AddSingleton<IHapticService, MauiHapticService>();

        return services;
    }
}
