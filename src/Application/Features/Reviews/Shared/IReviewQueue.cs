namespace QuickPR.Application.Features.Reviews.Shared;

public interface IReviewQueue
{
    Task Publish(Guid reviewId, CancellationToken cancellationToken);
}
