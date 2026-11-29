using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Reviews.QueueReview;

public class QueueReviewHandler(IReviewStore store, IReviewLock reviewLock, IReviewQueue queue)
{
    public async Task<QueueReviewResult> Handle(QueueReviewCommand command, CancellationToken cancellationToken)
    {
        if (!command.IsOpen || command.IsDraft || command.IsByBot)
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
            review.MarkQueued();
            result = QueueReviewResult.Queued;
        }

        await store.CompleteDelivery(command.DeliveryId, review, cancellationToken);
        return result;
    }
}
