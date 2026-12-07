using QuickPR.Application.Features.Reviews.Shared;

namespace QuickPR.Application.Features.Reviews.RequeuePendingReviews;

public class RequeuePendingReviewsHandler(IPendingReviews pendingReviews, IReviewQueue queue)
{
    public async Task<int> Handle(CancellationToken cancellationToken)
    {
        var reviewIds = await pendingReviews.List(cancellationToken);
        foreach (var reviewId in reviewIds)
        {
            await queue.Publish(reviewId, cancellationToken);
            await pendingReviews.MarkQueued(reviewId, cancellationToken);
        }

        return reviewIds.Count;
    }
}
