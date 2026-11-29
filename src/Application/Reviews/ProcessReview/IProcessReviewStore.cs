using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Reviews.ProcessReview;

public interface IProcessReviewStore
{
    Task<Review?> Find(Guid reviewId, CancellationToken cancellationToken);

    Task Save(CancellationToken cancellationToken);
}
