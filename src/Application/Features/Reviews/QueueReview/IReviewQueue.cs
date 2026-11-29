namespace QuickPR.Application.Features.Reviews.QueueReview;

public interface IReviewQueue
{
    Task Publish(Guid reviewId, CancellationToken cancellationToken);
}
