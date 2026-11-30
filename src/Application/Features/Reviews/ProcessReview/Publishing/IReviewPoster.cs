using QuickPR.Application.Features.Reviews.ProcessReview.Fetching;

namespace QuickPR.Application.Features.Reviews.ProcessReview.Publishing;

public interface IReviewPoster
{
    Task<bool> HasPosted(ReviewTarget target, string marker, CancellationToken cancellationToken);

    Task<bool> HasCommented(ReviewTarget target, string marker, CancellationToken cancellationToken);

    Task Comment(ReviewTarget target, string body, CancellationToken cancellationToken);

    Task<bool> Post(
        ReviewTarget target,
        string commitSha,
        string body,
        IReadOnlyList<ReviewComment> comments,
        CancellationToken cancellationToken);
}
