using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.Shared;

public interface IReviewStore
{
    Task<Review?> Find(Guid reviewId, CancellationToken cancellationToken);

    Task Save(CancellationToken cancellationToken);
}
