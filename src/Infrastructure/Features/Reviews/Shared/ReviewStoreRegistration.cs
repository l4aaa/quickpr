using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuickPR.Application.Features.Reviews.Shared;

namespace QuickPR.Infrastructure.Features.Reviews.Shared;

internal static class ReviewStoreRegistration
{
    public static void TryAddReviewStore(this IServiceCollection services) =>
        services.TryAddScoped<IReviewStore, ReviewStore>();
}
