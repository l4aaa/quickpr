namespace QuickPR.Application.Features.Reviews.ProcessReview.Fetching;

public interface IReviewTargets
{
    Task<ReviewTarget> Get(Guid reviewId, CancellationToken cancellationToken);
}

public record ReviewTarget(long InstallationId, string RepositoryFullName, int PullRequestNumber);
