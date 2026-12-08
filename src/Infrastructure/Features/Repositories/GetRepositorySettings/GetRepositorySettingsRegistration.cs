using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Repositories.GetRepositorySettings;
using QuickPR.Infrastructure.Features.Repositories.Shared;

namespace QuickPR.Infrastructure.Features.Repositories.GetRepositorySettings;

public static class GetRepositorySettingsRegistration
{
    public static IServiceCollection AddGetRepositorySettings(this IServiceCollection services)
    {
        services.TryAddRepositorySettings();
        return services.AddScoped<GetRepositorySettingsHandler>();
    }
}
