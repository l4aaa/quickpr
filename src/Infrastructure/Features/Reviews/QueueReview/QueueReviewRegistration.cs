using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Reviews.QueueReview;

namespace QuickPR.Infrastructure.Features.Reviews.QueueReview;

public static class QueueReviewRegistration
{
    public static IServiceCollection AddQueueReview(this IServiceCollection services) =>
        services
            .AddScoped<IQueueReviewStore, QueueReviewStore>()
            .AddSingleton<IReviewLock, RedisReviewLock>()
            .AddSingleton<IReviewQueue, RabbitMqReviewQueue>()
            .AddScoped<QueueReviewHandler>();
}
