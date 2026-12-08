using Microsoft.EntityFrameworkCore;
using QuickPR.Application.Features.Reviews.ListReviews;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Features.Reviews.ListReviews;

internal class ReviewList(QuickPrDbContext db) : IReviewList
{
    public async Task<IReadOnlyList<ReviewSummary>> Latest(
        long repositoryId, int count, CancellationToken cancellationToken) =>
        await (
                from review in db.Reviews
                join pullRequest in db.PullRequests on review.PullRequestId equals pullRequest.Id
                where pullRequest.RepositoryId == repositoryId
                orderby review.Id descending
                select new ReviewSummary(
                    review.Id,
                    pullRequest.Number,
                    pullRequest.Title,
                    review.HeadSha,
                    review.Status,
                    review.SkipReason,
                    db.Findings.Count(finding => finding.ReviewId == review.Id),
                    review.StartedAt,
                    review.FinishedAt))
            .Take(count)
            .ToListAsync(cancellationToken);
}
