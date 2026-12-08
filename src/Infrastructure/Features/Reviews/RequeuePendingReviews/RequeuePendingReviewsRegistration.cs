using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Reviews.RequeuePendingReviews;
using QuickPR.Infrastructure.Features.Reviews.Shared;

namespace QuickPR.Infrastructure.Features.Reviews.RequeuePendingReviews;

public static class RequeuePendingReviewsRegistration
{
    public static IServiceCollection AddRequeuePendingReviews(this IServiceCollection services)
    {
        services.TryAddReviewQueue();
        services.TryAddReviewProgress();
        return services
            .AddScoped<IPendingReviews, PendingReviews>()
            .AddScoped<RequeuePendingReviewsHandler>();
    }
}
