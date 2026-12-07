using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Reviews.WatchReviews;
using QuickPR.Infrastructure.Features.Repositories.Shared;

namespace QuickPR.Infrastructure.Features.Reviews.WatchReviews;

public static class WatchReviewsRegistration
{
    public static IServiceCollection AddWatchReviews(this IServiceCollection services)
    {
        services.TryAddRepositorySettings();
        return services.AddScoped<WatchReviewsHandler>();
    }
}
