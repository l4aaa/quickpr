using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.GetReview;

public interface IReviewDetails
{
    Task<ReviewDetails?> FindCompleted(
        long repositoryId, Guid reviewId, long userId, CancellationToken cancellationToken);
}

public record ReviewDetails(
    int PullRequestNumber,
    string PullRequestTitle,
    string HeadSha,
    IReadOnlyList<FindingDetails> Findings);

public record FindingDetails(
    Guid Id,
    string Path,
    int Line,
    string LineText,
    FindingCategory Category,
    Severity Severity,
    string Message,
    string? Suggestion,
    FeedbackDetails? Feedback);

public record FeedbackDetails(bool Helpful, string? Reason);
