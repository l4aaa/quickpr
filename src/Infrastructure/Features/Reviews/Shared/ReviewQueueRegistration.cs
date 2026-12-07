using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuickPR.Application.Features.Reviews.Shared;

namespace QuickPR.Infrastructure.Features.Reviews.Shared;

internal static class ReviewQueueRegistration
{
    public static void TryAddReviewQueue(this IServiceCollection services) =>
        services.TryAddSingleton<IReviewQueue, RabbitMqReviewQueue>();
}
