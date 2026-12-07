using Octokit;
using QuickPR.Application.Features.Reviews.ProcessReview.Fetching;
using QuickPR.Infrastructure.GitHub;

namespace QuickPR.Infrastructure.Features.Reviews.ProcessReview;

internal class GitHubPullRequestSource(GitHubInstallations installations) : IPullRequestSource
{
    private const int MaxPageSize = 100;

    public Task<PullRequestState> GetState(ReviewTarget target, CancellationToken cancellationToken)
    {
        var (owner, name) = target.Repository();

        return installations.Execute(target.InstallationId, async client =>
        {
            var pullRequest = await client.PullRequest.Get(owner, name, target.PullRequestNumber);
            return new PullRequestState(pullRequest.State.Value == ItemState.Open, pullRequest.Head.Sha,
                pullRequest.Draft, pullRequest.User?.Type == AccountType.Bot);
        }, cancellationToken);
    }

    public Task<IReadOnlyList<ChangedFile>> ListFiles(
        ReviewTarget target, int limit, CancellationToken cancellationToken)
    {
        var (owner, name) = target.Repository();
        var pageSize = Math.Min(limit, MaxPageSize);
        var pages = new ApiOptions { PageSize = pageSize, PageCount = (limit + pageSize - 1) / pageSize, StartPage = 1 };

        return installations.Execute<IReadOnlyList<ChangedFile>>(target.InstallationId, async client =>
        {
            var files = await client.PullRequest.Files(owner, name, target.PullRequestNumber, pages);
            return
            [
                .. files.Take(limit).Select(file => new ChangedFile(
                    file.FileName, file.Status == "removed", file.Changes, file.Patch))
            ];
        }, cancellationToken);
    }
}
