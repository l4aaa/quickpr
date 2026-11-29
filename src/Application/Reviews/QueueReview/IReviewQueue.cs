namespace QuickPR.Application.Reviews.QueueReview;

public interface IReviewQueue
{
    Task Publish(Guid reviewId, CancellationToken cancellationToken);
}
