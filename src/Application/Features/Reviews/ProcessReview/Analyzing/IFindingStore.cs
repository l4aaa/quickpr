using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;

public interface IFindingStore
{
    Task Replace(Guid reviewId, IReadOnlyList<Finding> findings, CancellationToken cancellationToken);
}
