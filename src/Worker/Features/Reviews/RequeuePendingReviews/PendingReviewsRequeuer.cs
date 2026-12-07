using QuickPR.Application.Features.Reviews.RequeuePendingReviews;
using QuickPR.Infrastructure;

namespace QuickPR.Worker.Features.Reviews.RequeuePendingReviews;

public class PendingReviewsRequeuer(IServiceScopeFactory scopes, ILogger<PendingReviewsRequeuer> logger)
    : BackgroundService
{
    private static readonly TimeSpan MigrationCheckInterval = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await scopes.WaitForMigrations(MigrationCheckInterval, stoppingToken);
        await using var scope = scopes.CreateAsyncScope();
        var requeued = await scope.ServiceProvider.GetRequiredService<RequeuePendingReviewsHandler>()
            .Handle(stoppingToken);
        logger.LogInformation("Queued {Count} reviews left pending", requeued);
    }
}
