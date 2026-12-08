using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Repositories.RecordInstalledRepositories;

namespace QuickPR.Infrastructure.Features.Repositories.RecordInstalledRepositories;

public static class RecordInstalledRepositoriesRegistration
{
    public static IServiceCollection AddRecordInstalledRepositories(this IServiceCollection services) =>
        services
            .AddScoped<IRecordInstalledRepositoriesStore, RecordInstalledRepositoriesStore>()
            .AddScoped<RecordInstalledRepositoriesHandler>();
}
