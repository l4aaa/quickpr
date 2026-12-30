using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Reviews.GetReview;
using QuickPR.Infrastructure.Features.Repositories.Shared;

namespace QuickPR.Infrastructure.Features.Reviews.GetReview;

public static class GetReviewRegistration
{
    public static IServiceCollection AddGetReview(this IServiceCollection services)
    {
        services.TryAddRepositorySettings();
        return services
            .AddScoped<IReviewDetails, ReviewDetailsReader>()
            .AddScoped<GetReviewHandler>();
    }
}
