using QuickPR.Infrastructure;
using QuickPR.Infrastructure.Features.Reviews.FailReview;
using QuickPR.Infrastructure.Features.Reviews.ProcessReview;
using QuickPR.Infrastructure.Features.Reviews.RequeuePendingReviews;
using QuickPR.Infrastructure.GitHub;
using QuickPR.Worker.Features.Reviews.RequeuePendingReviews;

namespace QuickPR.Worker.Features.Reviews.ProcessReview;

public static class ReviewConsumerRegistration
{
    private static readonly ReviewRetryPolicy RetryPolicy = new(MaxAttempts: 3, Delay: TimeSpan.FromMinutes(1));

    public static IServiceCollection AddReviewWorker(this IServiceCollection services, IConfiguration configuration) =>
        services
            .AddSharedInfrastructure(name => configuration.GetConnectionString(name)
                                             ?? throw new InvalidOperationException($"Connection string {name} is not configured"))
            .AddGitHubApp(new GitHubAppOptions(
                Required(configuration, "GitHub:AppId"), Required(configuration, "GitHub:PrivateKeyPath")))
            .AddReviewAnalysis(new OllamaOptions(
                Required(configuration, "Ollama:BaseUrl"),
                Required(configuration, "Ollama:ReviewModel"),
                Required(configuration, "Ollama:EmbedModel")))
            .AddPullRequestFetching()
            .AddReviewPublishing()
            .AddReviewConsumer(RetryPolicy)
            .AddRequeuePendingReviews()
            .AddHostedService<PendingReviewsRequeuer>();

    public static IServiceCollection AddReviewConsumer(this IServiceCollection services, ReviewRetryPolicy retryPolicy) =>
        services
            .AddProcessReview()
            .AddFailReview()
            .AddSingleton(retryPolicy)
            .AddHostedService<ReviewJobConsumer>();

    private static string Required(IConfiguration configuration, string key) =>
        configuration[key] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"{key} is not configured");
}
