using QuickPR.Domain.Repositories;

namespace QuickPR.Application.Features.Reviews.ProcessReview;

public interface IReviewSettings
{
    Task<RepositorySettings> For(Guid reviewId, CancellationToken cancellationToken);
}
