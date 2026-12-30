using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuickPR.Application.Features.Reviews.Shared;

namespace QuickPR.Infrastructure.Features.Reviews.Shared;

internal static class ReviewCheckRegistration
{
    public static void TryAddReviewCheck(this IServiceCollection services) =>
        services.TryAddScoped<IReviewCheck, GitHubReviewCheck>();
}
