using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.ProcessReview.Fetching;

public class PullRequestFetcher(IReviewTargets targets, IPullRequestSource source)
{
    public const int MaxFiles = 20;
    public const int MaxChangedLines = 800;

    public async Task<FetchResult> Fetch(Review review, CancellationToken cancellationToken)
    {
        var target = await targets.Get(review.Id, cancellationToken);

        var state = await source.GetState(target, cancellationToken);
        if ((Staleness(state, review) ?? Exclusion(state)) is { } before)
        {
            return FetchResult.Skip(before);
        }

        var files = await source.ListFiles(target, MaxFiles + 1, cancellationToken);

        if (await FindStaleness(target, review, cancellationToken) is { } after)
        {
            return FetchResult.Skip(after);
        }

        if (files.Count > MaxFiles)
        {
            return FetchResult.Skip(SkipReason.TooManyFiles);
        }

        if (files.Where(file => !file.IsRemoved).Sum(file => file.ChangedLines) > MaxChangedLines)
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

    public async Task<SkipReason?> FindStaleness(
        ReviewTarget target, Review review, CancellationToken cancellationToken) =>
        Staleness(await source.GetState(target, cancellationToken), review);

    private static SkipReason? Staleness(PullRequestState state, Review review) =>
        !state.IsOpen ? SkipReason.Closed
        : state.HeadSha != review.HeadSha ? SkipReason.Outdated
        : null;

    private static SkipReason? Exclusion(PullRequestState state) =>
        state.IsDraft ? SkipReason.Draft
        : state.IsByBot ? SkipReason.ByBot
        : null;
}
