using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Reviews.QueueReview;
using QuickPR.Infrastructure.Features.Reviews.Shared;

namespace QuickPR.Infrastructure.Features.Reviews.QueueReview;

public static class QueueReviewRegistration
{
    public static IServiceCollection AddQueueReview(this IServiceCollection services)
    {
        services.TryAddReviewQueue();
        services.TryAddReviewProgress();
        return services
            .AddScoped<IQueueReviewStore, QueueReviewStore>()
            .AddSingleton<IReviewLock, RedisReviewLock>()
            .AddScoped<QueueReviewHandler>();
    }
}
