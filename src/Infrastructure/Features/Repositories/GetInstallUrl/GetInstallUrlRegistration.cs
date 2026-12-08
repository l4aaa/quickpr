using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Repositories.GetInstallUrl;

namespace QuickPR.Infrastructure.Features.Repositories.GetInstallUrl;

public static class GetInstallUrlRegistration
{
    public static IServiceCollection AddGetInstallUrl(this IServiceCollection services) =>
        services
            .AddSingleton<IAppInstallUrl, GitHubAppInstallUrl>()
            .AddScoped<GetInstallUrlHandler>();
}
