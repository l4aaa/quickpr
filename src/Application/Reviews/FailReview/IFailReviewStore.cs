using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Reviews.FailReview;

public interface IFailReviewStore
{
    Task<Review?> Find(Guid reviewId, CancellationToken cancellationToken);

    Task Save(CancellationToken cancellationToken);
}
