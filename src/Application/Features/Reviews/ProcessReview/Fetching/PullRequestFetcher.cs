using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.ProcessReview.Fetching;

public class PullRequestFetcher(IReviewTargets targets, IPullRequestSource source)
{
    private const int MaxFiles = 20;
    private const int MaxChangedLines = 800;

    public async Task<FetchResult> Fetch(Review review, CancellationToken cancellationToken)
    {
        var target = await targets.Get(review.Id, cancellationToken);

        if (await FindStaleness(target, review, cancellationToken) is { } before)
        {
            return FetchResult.Skip(before);
        }

        var files = await source.ListFiles(target, cancellationToken);

        if (await FindStaleness(target, review, cancellationToken) is { } after)
        {
            return FetchResult.Skip(after);
        }

        if (files.Count > MaxFiles)
        {
            return FetchResult.Skip(SkipReason.TooManyFiles);
        }

        if (files.Sum(file => file.ChangedLines) > MaxChangedLines)
        {
            return FetchResult.Skip(SkipReason.TooManyLines);
        }

        ReviewableFile[] reviewable =
        [
            .. files
                .Where(file => !file.IsRemoved && !string.IsNullOrEmpty(file.Patch))
                .Select(file => new ReviewableFile(file.Path, file.Patch!))
        ];

        return reviewable.Length == 0
            ? FetchResult.Skip(SkipReason.NothingToReview)
            : new FetchResult(null, reviewable);
    }

    private async Task<SkipReason?> FindStaleness(
        ReviewTarget target, Review review, CancellationToken cancellationToken)
    {
        var state = await source.GetState(target, cancellationToken);
        if (!state.IsOpen)
        {
            return SkipReason.Closed;
        }

        return state.HeadSha == review.HeadSha ? null : SkipReason.Outdated;
    }
}
