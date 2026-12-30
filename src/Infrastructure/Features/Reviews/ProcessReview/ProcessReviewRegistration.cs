using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuickPR.Application.Features.Reviews.ProcessReview;
using QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;
using QuickPR.Application.Features.Reviews.ProcessReview.Fetching;
using QuickPR.Application.Features.Reviews.ProcessReview.Publishing;
using QuickPR.Infrastructure.Features.Reviews.Shared;

namespace QuickPR.Infrastructure.Features.Reviews.ProcessReview;

public static class ProcessReviewRegistration
{
    public static IServiceCollection AddProcessReview(this IServiceCollection services)
    {
        services.TryAddReviewStore();
        services.TryAddReviewProgress();
        services.TryAddSingleton(TimeProvider.System);
        return services.AddScoped<ProcessReviewHandler>();
    }

    public static IServiceCollection AddReviewAnalysis(this IServiceCollection services, OllamaOptions options)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddReviewProgress();
        return services
            .AddSingleton(options)
            .AddKeyedSingleton<HttpMessageHandler>("Ollama",
                (_, _) => new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) })
            .AddSingleton<ILlmProvider, OllamaLlmProvider>()
            .AddSingleton<OllamaEmbedder>()
            .AddScoped<IFeedbackExamples, FeedbackExamples>()
            .AddScoped<IFindingStore, FindingStore>()
            .AddScoped<ReviewAnalyzer>();
    }

    public static IServiceCollection AddPullRequestFetching(this IServiceCollection services) =>
        services
            .AddSingleton<IPullRequestSource, GitHubPullRequestSource>()
            .AddScoped<IReviewTargets, ReviewTargets>()
            .AddScoped<PullRequestFetcher>();

    public static IServiceCollection AddReviewPublishing(this IServiceCollection services)
    {
        services.TryAddReviewCheck();
        return services
            .AddScoped<IReviewSettings, ReviewSettings>()
            .AddScoped<IPostedFindings, PostedFindings>()
            .AddSingleton<IReviewPoster, GitHubReviewPoster>()
            .AddScoped<IReviewPipeline, ReviewPipeline>();
    }
}
