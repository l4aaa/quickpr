using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuickPR.Application.Features.Repositories.Shared;

namespace QuickPR.Infrastructure.Features.Repositories.Shared;

internal static class RepositorySettingsRegistration
{
    public static void TryAddRepositorySettings(this IServiceCollection services)
    {
        services.TryAddSingleton<IRepositoryAccess, GitHubRepositoryAccess>();
        services.TryAddScoped<IRepositorySettingsStore, RepositorySettingsStore>();
    }
}
