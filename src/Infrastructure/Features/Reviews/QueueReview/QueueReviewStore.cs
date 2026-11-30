using Microsoft.EntityFrameworkCore;
using QuickPR.Application.Features.Reviews.QueueReview;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Features.Reviews.QueueReview;

internal class QueueReviewStore(QuickPrDbContext db) : IQueueReviewStore
{
    public Task<bool> IsDeliveryCompleted(string deliveryId, CancellationToken cancellationToken) =>
        db.WebhookDeliveries.AnyAsync(delivery => delivery.Id == deliveryId, cancellationToken);

    public async Task<Review> GetOrCreateReview(QueueReviewCommand command, CancellationToken cancellationToken)
    {
        var (repository, pullRequest) = (command.Repository, command.PullRequest);

        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "Repositories" ("Id", "FullName", "InstallationId")
            VALUES ({repository.Id}, {repository.FullName}, {repository.InstallationId})
            ON CONFLICT ("Id") DO UPDATE
            SET "FullName" = excluded."FullName", "InstallationId" = excluded."InstallationId"
            """, cancellationToken);
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "PullRequests" ("Id", "RepositoryId", "Number", "Title")
            VALUES ({pullRequest.Id}, {pullRequest.RepositoryId}, {pullRequest.Number}, {pullRequest.Title})
            ON CONFLICT ("Id") DO UPDATE SET "Title" = excluded."Title"
            """, cancellationToken);
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "Reviews" ("Id", "PullRequestId", "HeadSha", "Status")
            VALUES ({Guid.CreateVersion7()}, {pullRequest.Id}, {command.HeadSha}, {nameof(ReviewStatus.Pending)})
            ON CONFLICT ("PullRequestId", "HeadSha") DO NOTHING
            """, cancellationToken);

        var sameCommit = db.Reviews.Where(
            review => review.PullRequestId == pullRequest.Id && review.HeadSha == command.HeadSha);
        await sameCommit
            .Where(review => review.Status == ReviewStatus.Failed
                             || (review.Status == ReviewStatus.Skipped
                                 && (review.SkipReason == SkipReason.Closed || review.SkipReason == SkipReason.Draft)))
            .ExecuteUpdateAsync(update => update
                .SetProperty(review => review.Status, ReviewStatus.Pending)
                .SetProperty(review => review.SkipReason, (SkipReason?)null), cancellationToken);

        return await sameCommit.AsNoTracking().SingleAsync(cancellationToken);
    }

    public async Task CompleteDelivery(string deliveryId, Guid reviewId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        await db.Reviews
            .Where(review => review.Id == reviewId && review.Status == ReviewStatus.Pending)
            .ExecuteUpdateAsync(
                update => update.SetProperty(review => review.Status, ReviewStatus.Queued), cancellationToken);
        db.WebhookDeliveries.Add(new WebhookDelivery(deliveryId));
        await db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }
}
