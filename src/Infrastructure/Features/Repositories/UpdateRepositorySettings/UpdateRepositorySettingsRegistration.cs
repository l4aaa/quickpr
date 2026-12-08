using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Repositories.UpdateRepositorySettings;
using QuickPR.Infrastructure.Features.Repositories.Shared;

namespace QuickPR.Infrastructure.Features.Repositories.UpdateRepositorySettings;

public static class UpdateRepositorySettingsRegistration
{
    public static IServiceCollection AddUpdateRepositorySettings(this IServiceCollection services)
    {
        services.TryAddRepositorySettings();
        return services.AddScoped<UpdateRepositorySettingsHandler>();
    }
}
