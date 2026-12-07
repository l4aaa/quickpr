using QuickPR.Application.Features.Reviews.Shared;
using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.QueueReview;

public class QueueReviewHandler(
    IQueueReviewStore store,
    IReviewLock reviewLock,
    IReviewQueue queue,
    IReviewProgress progress)
{
    public async Task<QueueReviewResult> Handle(QueueReviewCommand command, CancellationToken cancellationToken)
    {
        if (!command.IsOpen)
        {
            return QueueReviewResult.Skipped;
        }

        await using var heldLock = await reviewLock.TryAcquire(command.PullRequest.Id, command.HeadSha);
        if (heldLock is null)
        {
            return QueueReviewResult.Busy;
        }

        if (await store.IsDeliveryCompleted(command.DeliveryId, cancellationToken))
        {
            return QueueReviewResult.Duplicate;
        }

        var review = await store.GetOrCreateReview(command, cancellationToken);
        var result = QueueReviewResult.Duplicate;
        if (review.Status == ReviewStatus.Pending)
        {
            await queue.Publish(review.Id, cancellationToken);
            result = QueueReviewResult.Queued;
        }

        await store.CompleteDelivery(command.DeliveryId, review.Id, cancellationToken);
        if (result == QueueReviewResult.Queued)
        {
            await progress.Report(new ReviewProgress(review.Id, ReviewStatus.Queued), cancellationToken);
        }

        return result;
    }
}
