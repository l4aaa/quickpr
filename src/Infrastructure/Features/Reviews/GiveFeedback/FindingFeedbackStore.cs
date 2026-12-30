using Microsoft.EntityFrameworkCore;
using QuickPR.Application.Features.Reviews.GiveFeedback;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Features.Reviews.GiveFeedback;

internal class FindingFeedbackStore(QuickPrDbContext db) : IFindingFeedbackStore
{
    public Task<bool> AcceptsFeedback(long repositoryId, Guid findingId, CancellationToken cancellationToken) =>
        (
            from finding in db.Findings
            join review in db.Reviews on finding.ReviewId equals review.Id
            join pullRequest in db.PullRequests on review.PullRequestId equals pullRequest.Id
            where finding.Id == findingId
                  && review.Status == ReviewStatus.Completed
                  && pullRequest.RepositoryId == repositoryId
            select finding.Id)
        .AnyAsync(cancellationToken);

    public Task Save(FindingFeedback feedback, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlAsync($"""
            INSERT INTO "FindingFeedback" ("FindingId", "UserId", "Helpful", "Reason")
            VALUES ({feedback.FindingId}, {feedback.UserId}, {feedback.Helpful}, {feedback.Reason})
            ON CONFLICT ("FindingId", "UserId") DO UPDATE
            SET "Helpful" = excluded."Helpful", "Reason" = excluded."Reason"
            """, cancellationToken);
}
