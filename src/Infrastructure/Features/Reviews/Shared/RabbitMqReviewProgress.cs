using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using QuickPR.Application.Features.Reviews.Shared;
using QuickPR.Infrastructure.Messaging;
using QuickPR.Infrastructure.Persistence;
using RabbitMQ.Client;

namespace QuickPR.Infrastructure.Features.Reviews.Shared;

internal class RabbitMqReviewProgress(
    QuickPrDbContext db,
    RabbitMqConnection rabbitMq,
    ILogger<RabbitMqReviewProgress> logger) : IReviewProgress
{
    private readonly Dictionary<Guid, long> _repositories = [];

    public async Task Report(ReviewProgress progress, CancellationToken cancellationToken)
    {
        try
        {
            var repositoryId = await RepositoryOf(progress.ReviewId, cancellationToken);
            var message = new ReviewProgressMessage(
                progress.ReviewId, repositoryId, progress.Status, progress.ChunksDone, progress.Chunks);

            var connection = await rabbitMq.Get(cancellationToken);
            await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
            await ReviewProgressExchange.Declare(channel, cancellationToken);
            await channel.BasicPublishAsync(ReviewProgressExchange.Name, "",
                JsonSerializer.SerializeToUtf8Bytes(message, ReviewProgressExchange.Json), cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Could not report progress of review {ReviewId}", progress.ReviewId);
        }
    }

    private async Task<long> RepositoryOf(Guid reviewId, CancellationToken cancellationToken)
    {
        if (!_repositories.TryGetValue(reviewId, out var repositoryId))
        {
            repositoryId = await (
                    from review in db.Reviews
                    join pullRequest in db.PullRequests on review.PullRequestId equals pullRequest.Id
                    where review.Id == reviewId
                    select pullRequest.RepositoryId)
                .SingleAsync(cancellationToken);
            _repositories[reviewId] = repositoryId;
        }

        return repositoryId;
    }
}
