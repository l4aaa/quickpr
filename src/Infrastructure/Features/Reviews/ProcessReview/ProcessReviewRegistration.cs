using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Reviews.ProcessReview;
using QuickPR.Application.Features.Reviews.ProcessReview.Fetching;
using QuickPR.Infrastructure.Features.Reviews.Shared;

namespace QuickPR.Infrastructure.Features.Reviews.ProcessReview;

public static class ProcessReviewRegistration
{
    public static IServiceCollection AddProcessReview(this IServiceCollection services)
    {
        services.TryAddReviewStore();
        return services.AddScoped<ProcessReviewHandler>();
    }

    public static IServiceCollection AddPullRequestFetching(this IServiceCollection services) =>
        services
            .AddSingleton<IPullRequestSource, GitHubPullRequestSource>()
            .AddScoped<IReviewTargets, ReviewTargets>()
            .AddScoped<PullRequestFetcher>();
}
