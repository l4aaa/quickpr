using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Reviews.ListReviews;
using QuickPR.Infrastructure.Features.Repositories.Shared;

namespace QuickPR.Infrastructure.Features.Reviews.ListReviews;

public static class ListReviewsRegistration
{
    public static IServiceCollection AddListReviews(this IServiceCollection services)
    {
        services.TryAddRepositorySettings();
        return services
            .AddScoped<IReviewList, ReviewList>()
            .AddScoped<ListReviewsHandler>();
    }
}
