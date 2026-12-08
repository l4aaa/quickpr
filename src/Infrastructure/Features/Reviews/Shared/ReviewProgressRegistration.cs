using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuickPR.Application.Features.Reviews.Shared;

namespace QuickPR.Infrastructure.Features.Reviews.Shared;

internal static class ReviewProgressRegistration
{
    public static void TryAddReviewProgress(this IServiceCollection services) =>
        services.TryAddScoped<IReviewProgress, RabbitMqReviewProgress>();
}
