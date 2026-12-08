using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.Shared;

public interface IReviewProgress
{
    Task Report(ReviewProgress progress, CancellationToken cancellationToken);
}

public record ReviewProgress(Guid ReviewId, ReviewStatus Status, int? ChunksDone = null, int? Chunks = null);
