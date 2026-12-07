namespace QuickPR.Application.Features.Reviews.ProcessReview.Fetching;

public interface IPullRequestSource
{
    Task<PullRequestState> GetState(ReviewTarget target, CancellationToken cancellationToken);

    Task<IReadOnlyList<ChangedFile>> ListFiles(ReviewTarget target, int limit, CancellationToken cancellationToken);
}

public record PullRequestState(bool IsOpen, string HeadSha, bool IsDraft, bool IsByBot);

public record ChangedFile(string Path, bool IsRemoved, int ChangedLines, string? Patch);
