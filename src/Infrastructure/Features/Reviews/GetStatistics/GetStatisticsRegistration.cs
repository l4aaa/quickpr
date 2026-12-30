using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuickPR.Application.Features.Reviews.GetStatistics;
using QuickPR.Infrastructure.Features.Repositories.Shared;

namespace QuickPR.Infrastructure.Features.Reviews.GetStatistics;

public static class GetStatisticsRegistration
{
    public static IServiceCollection AddGetStatistics(this IServiceCollection services)
    {
        services.TryAddRepositorySettings();
        services.TryAddSingleton(TimeProvider.System);
        return services
            .AddScoped<IReviewStatistics, ReviewStatistics>()
            .AddScoped<GetStatisticsHandler>();
    }
}
