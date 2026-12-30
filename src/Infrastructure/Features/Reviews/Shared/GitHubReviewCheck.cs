using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Octokit;
using QuickPR.Application.Features.Reviews.Shared;
using QuickPR.Infrastructure.GitHub;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Features.Reviews.Shared;

internal class GitHubReviewCheck(
    QuickPrDbContext db, GitHubInstallations installations, ILogger<GitHubReviewCheck> logger) : IReviewCheck
{
    private const string Name = "QuickPR";

    public Task Start(Guid reviewId, CancellationToken cancellationToken) =>
        Try(reviewId, async (checks, commit) =>
        {
            if (await FindOpen(checks, commit, reviewId) is null)
            {
                await checks.Create(commit.RepositoryId, new NewCheckRun(Name, commit.HeadSha)
                {
                    ExternalId = reviewId.ToString(),
                    Status = CheckStatus.InProgress
                });
            }
        }, cancellationToken);

    public Task Complete(Guid reviewId, CheckOutcome outcome, CancellationToken cancellationToken) =>
        Try(reviewId, async (checks, commit) =>
        {
            if (await FindOpen(checks, commit, reviewId) is { } open)
            {
                await checks.Update(commit.RepositoryId, open.Id, new CheckRunUpdate
                {
                    Status = CheckStatus.Completed,
                    Conclusion = CheckConclusion.Neutral,
                    Output = new NewCheckRunOutput(outcome.Title, outcome.Summary)
                });
            }
        }, cancellationToken);

    private async Task Try(
        Guid reviewId, Func<ICheckRunsClient, ReviewedCommit, Task> change, CancellationToken cancellationToken)
    {
        try
        {
            var commit = await (
                    from review in db.Reviews
                    join pullRequest in db.PullRequests on review.PullRequestId equals pullRequest.Id
                    join repository in db.Repositories on pullRequest.RepositoryId equals repository.Id
                    where review.Id == reviewId
                    select new ReviewedCommit(repository.InstallationId, repository.Id, review.HeadSha))
                .SingleAsync(cancellationToken);
            await installations.Execute(commit.InstallationId, async client =>
            {
                await change(client.Check.Run, commit);
                return true;
            }, cancellationToken);
        }
        catch (Exception exception) when (exception is not GitHubRateLimitedException
                                          && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Could not update the check run of review {ReviewId}", reviewId);
        }
    }

    private static async Task<CheckRun?> FindOpen(ICheckRunsClient checks, ReviewedCommit commit, Guid reviewId)
    {
        var runs = await checks.GetAllForReference(
            commit.RepositoryId, commit.HeadSha, new CheckRunRequest { CheckName = Name });

        return runs.CheckRuns.FirstOrDefault(
            run => run.ExternalId == reviewId.ToString() && run.Status.Value != CheckStatus.Completed);
    }

    private record ReviewedCommit(long InstallationId, long RepositoryId, string HeadSha);
}
