namespace QuickPR.Application.Features.Reviews.QueueReview;

public interface IReviewLock
{
    Task<IAsyncDisposable?> TryAcquire(long pullRequestId, string headSha);
}
