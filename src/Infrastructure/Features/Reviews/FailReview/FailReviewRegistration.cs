using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuickPR.Application.Features.Reviews.FailReview;
using QuickPR.Infrastructure.Features.Reviews.Shared;

namespace QuickPR.Infrastructure.Features.Reviews.FailReview;

public static class FailReviewRegistration
{
    public static IServiceCollection AddFailReview(this IServiceCollection services)
    {
        services.TryAddReviewStore();
        services.TryAddReviewProgress();
        services.TryAddReviewCheck();
        services.TryAddSingleton(TimeProvider.System);
        return services.AddScoped<FailReviewHandler>();
    }
}
