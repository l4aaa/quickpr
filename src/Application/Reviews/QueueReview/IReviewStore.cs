using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Reviews.QueueReview;

public interface IReviewStore
{
    Task<bool> IsDeliveryCompleted(string deliveryId, CancellationToken cancellationToken);

    Task<Review> GetOrCreateReview(QueueReviewCommand command, CancellationToken cancellationToken);

    Task CompleteDelivery(string deliveryId, Guid reviewId, CancellationToken cancellationToken);
}
