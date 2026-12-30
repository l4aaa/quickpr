using Microsoft.EntityFrameworkCore;
using QuickPR.Application.Features.Reviews.GetReview;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Features.Reviews.GetReview;

internal class ReviewDetailsReader(QuickPrDbContext db) : IReviewDetails
{
    public async Task<ReviewDetails?> FindCompleted(
        long repositoryId, Guid reviewId, long userId, CancellationToken cancellationToken)
    {
        var header = await (
                from review in db.Reviews
                join pullRequest in db.PullRequests on review.PullRequestId equals pullRequest.Id
                where review.Id == reviewId
                      && review.Status == ReviewStatus.Completed
                      && pullRequest.RepositoryId == repositoryId
                select new { pullRequest.Number, pullRequest.Title, review.HeadSha })
            .SingleOrDefaultAsync(cancellationToken);
        if (header is null)
        {
            return null;
        }

        var findings = await (
                from finding in db.Findings
                where finding.ReviewId == reviewId
                orderby finding.Path, finding.Line
                select new FindingDetails(
                    finding.Id,
                    finding.Path,
                    finding.Line,
                    finding.LineText,
                    finding.Category,
                    finding.Severity,
                    finding.Message,
                    finding.Suggestion,
                    db.FindingFeedback
                        .Where(feedback => feedback.FindingId == finding.Id && feedback.UserId == userId)
                        .Select(feedback => new FeedbackDetails(feedback.Helpful, feedback.Reason))
                        .SingleOrDefault()))
            .ToListAsync(cancellationToken);

        return new ReviewDetails(header.Number, header.Title, header.HeadSha, findings);
    }
}
