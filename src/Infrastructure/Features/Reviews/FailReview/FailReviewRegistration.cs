using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Reviews.FailReview;
using QuickPR.Infrastructure.Features.Reviews.Shared;

namespace QuickPR.Infrastructure.Features.Reviews.FailReview;

public static class FailReviewRegistration
{
    public static IServiceCollection AddFailReview(this IServiceCollection services)
    {
        services.TryAddReviewStore();
        return services.AddScoped<FailReviewHandler>();
    }
}
