using Microsoft.EntityFrameworkCore;
using QuickPR.Application.Reviews.QueueReview;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Reviews.QueueReview;

public class ReviewStore(QuickPrDbContext db) : IReviewStore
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

        return await db.Reviews.SingleAsync(
            review => review.PullRequestId == pullRequest.Id && review.HeadSha == command.HeadSha,
            cancellationToken);
    }

    public Task CompleteDelivery(string deliveryId, Review review, CancellationToken cancellationToken)
    {
        db.Reviews.Update(review);
        db.WebhookDeliveries.Add(new WebhookDelivery(deliveryId));
        return db.SaveChangesAsync(cancellationToken);
    }
}
