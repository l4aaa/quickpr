using QuickPR.Application.Features.Reviews.ProcessReview.Fetching;
using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.ProcessReview.Publishing;

public static class SkipNotice
{
    public static string Marker(SkipReason reason) => $"<!-- quickpr-skip:{reason} -->";

    public static string? Compose(SkipReason reason) =>
        Explanation(reason) is { } explanation ? $"{Marker(reason)}\n{explanation}" : null;

    public static string CheckSummary(SkipReason reason) => Explanation(reason) ?? reason switch
    {
        SkipReason.Closed => "The pull request was closed before the review finished.",
        SkipReason.Outdated => "A newer commit replaced this one before the review finished.",
        _ => "There are no changed lines to review."
    };

    private static string? Explanation(SkipReason reason) => reason switch
    {
        SkipReason.Draft =>
            "QuickPR does not review draft pull requests. Mark this pull request ready for review to get a review.",
        SkipReason.ByBot => "QuickPR does not review pull requests opened by bots.",
        SkipReason.TooManyFiles =>
            $"QuickPR did not review this pull request because it changes more than {PullRequestFetcher.MaxFiles} files. Split it into smaller pull requests to get a review.",
        SkipReason.TooManyLines =>
            $"QuickPR did not review this pull request because it changes more than {PullRequestFetcher.MaxChangedLines} lines. Split it into smaller pull requests to get a review.",
        _ => null
    };
}
