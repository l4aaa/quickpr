using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.ProcessReview;

public interface IReviewPipeline
{
    Task<SkipReason?> Run(Review review, CancellationToken cancellationToken);
}
