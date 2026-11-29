using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Repositories.ListRepositories;

namespace QuickPR.Infrastructure.Features.Repositories.ListRepositories;

public static class ListRepositoriesRegistration
{
    public static IServiceCollection AddListRepositories(this IServiceCollection services) =>
        services
            .AddSingleton<IInstalledRepositories, GitHubInstalledRepositories>()
            .AddScoped<ListRepositoriesHandler>();
}
