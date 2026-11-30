using Octokit;
using QuickPR.Application.Features.Reviews.ProcessReview.Fetching;
using QuickPR.Application.Features.Reviews.ProcessReview.Publishing;
using QuickPR.Infrastructure.GitHub;

namespace QuickPR.Infrastructure.Features.Reviews.ProcessReview;

internal class GitHubReviewPoster(GitHubInstallations installations) : IReviewPoster
{
    private static readonly ApiOptions AllPages = new() { PageSize = 100 };

    public Task<bool> HasPosted(ReviewTarget target, string marker, CancellationToken cancellationToken)
    {
        var (owner, name) = target.Repository();

        return installations.Execute(target.InstallationId, async client =>
        {
            var reviews = await client.PullRequest.Review.GetAll(owner, name, target.PullRequestNumber, AllPages);
            return reviews.Any(review => review.Body?.Contains(marker, StringComparison.Ordinal) == true);
        }, cancellationToken);
    }

    public Task<bool> HasCommented(ReviewTarget target, string marker, CancellationToken cancellationToken)
    {
        var (owner, name) = target.Repository();

        return installations.Execute(target.InstallationId, async client =>
        {
            var comments = await client.Issue.Comment.GetAllForIssue(owner, name, target.PullRequestNumber, AllPages);
            return comments.Any(comment => comment.Body?.Contains(marker, StringComparison.Ordinal) == true);
        }, cancellationToken);
    }

    public Task Comment(ReviewTarget target, string body, CancellationToken cancellationToken)
    {
        var (owner, name) = target.Repository();

        return installations.Execute(target.InstallationId,
            client => client.Issue.Comment.Create(owner, name, target.PullRequestNumber, body), cancellationToken);
    }

    public Task<bool> Post(
        ReviewTarget target,
        string commitSha,
        string body,
        IReadOnlyList<ReviewComment> comments,
        CancellationToken cancellationToken)
    {
        var (owner, name) = target.Repository();
        var request = new
        {
            commit_id = commitSha,
            body,
            @event = "COMMENT",
            comments = comments.Select(comment => new
            {
                path = comment.Path, line = comment.Line, side = "RIGHT", body = comment.Body
            }).ToArray()
        };

        return installations.Execute(target.InstallationId, async client =>
        {
            try
            {
                await client.Connection.Post<PullRequestReview>(
                    new Uri($"repos/{owner}/{name}/pulls/{target.PullRequestNumber}/reviews", UriKind.Relative),
                    request, "application/vnd.github+json", "application/json");
                return true;
            }
            catch (ApiValidationException) when (comments.Count > 0)
            {
                return false;
            }
        }, cancellationToken);
    }
}
