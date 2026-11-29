using QuickPR.Application.Reviews.FailReview;
using QuickPR.Application.Reviews.ProcessReview;

namespace QuickPR.Worker.Reviews.ProcessReview;

public static class ReviewConsumerRegistration
{
    public static IServiceCollection AddReviewConsumer(this IServiceCollection services, ReviewRetryPolicy retryPolicy) =>
        services
            .AddSingleton(retryPolicy)
            .AddScoped<ProcessReviewHandler>()
            .AddScoped<FailReviewHandler>()
            .AddHostedService<ReviewJobConsumer>();
}
