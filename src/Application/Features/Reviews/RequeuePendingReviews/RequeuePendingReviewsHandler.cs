using QuickPR.Application.Features.Reviews.Shared;
using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.RequeuePendingReviews;

public class RequeuePendingReviewsHandler(
    IPendingReviews pendingReviews,
    IReviewQueue queue,
    IReviewProgress progress)
{
    public async Task<int> Handle(CancellationToken cancellationToken)
    {
        var reviewIds = await pendingReviews.List(cancellationToken);
        foreach (var reviewId in reviewIds)
        {
            await queue.Publish(reviewId, cancellationToken);
            await pendingReviews.MarkQueued(reviewId, cancellationToken);
            await progress.Report(new ReviewProgress(reviewId, ReviewStatus.Queued), cancellationToken);
        }

        return reviewIds.Count;
    }
}
