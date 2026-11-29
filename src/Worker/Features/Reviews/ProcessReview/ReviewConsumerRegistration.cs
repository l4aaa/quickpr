using QuickPR.Infrastructure.Features.Reviews.FailReview;
using QuickPR.Infrastructure.Features.Reviews.ProcessReview;

namespace QuickPR.Worker.Features.Reviews.ProcessReview;

public static class ReviewConsumerRegistration
{
    public static IServiceCollection AddReviewConsumer(this IServiceCollection services, ReviewRetryPolicy retryPolicy) =>
        services
            .AddProcessReview()
            .AddFailReview()
            .AddSingleton(retryPolicy)
            .AddHostedService<ReviewJobConsumer>();
}
