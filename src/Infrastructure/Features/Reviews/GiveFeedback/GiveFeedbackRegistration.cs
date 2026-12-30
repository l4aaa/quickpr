using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Reviews.GiveFeedback;
using QuickPR.Infrastructure.Features.Repositories.Shared;

namespace QuickPR.Infrastructure.Features.Reviews.GiveFeedback;

public static class GiveFeedbackRegistration
{
    public static IServiceCollection AddGiveFeedback(this IServiceCollection services)
    {
        services.TryAddRepositorySettings();
        return services
            .AddScoped<IFindingFeedbackStore, FindingFeedbackStore>()
            .AddScoped<GiveFeedbackHandler>();
    }
}
