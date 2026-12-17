using Microsoft.Extensions.DependencyInjection;
using WordStep.Application.Services;

namespace WordStep.Application;

/// <summary>
/// Registers Application layer services into the dependency injection container.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<BoardValidator>();
        services.AddSingleton<WordSelector>();
        services.AddSingleton<CrosswordGeneratorEngine>();

        return services;
    }
}
