using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.ListReviews;

public interface IReviewList
{
    Task<IReadOnlyList<ReviewSummary>> Latest(long repositoryId, int count, CancellationToken cancellationToken);
}

public record ReviewSummary(
    Guid Id,
    int PullRequestNumber,
    string PullRequestTitle,
    string HeadSha,
    ReviewStatus Status,
    SkipReason? SkipReason,
    int Findings,
    DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt);
