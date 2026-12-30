using QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;
using QuickPR.Application.Features.Reviews.ProcessReview.Fetching;
using QuickPR.Application.Features.Reviews.ProcessReview.Publishing;
using QuickPR.Application.Features.Reviews.Shared;
using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.ProcessReview;

public class ReviewPipeline(
    PullRequestFetcher fetcher,
    IReviewTargets targets,
    IReviewSettings settings,
    ReviewAnalyzer analyzer,
    IPostedFindings postedFindings,
    IReviewPoster poster,
    IReviewCheck check) : IReviewPipeline
{
    private static readonly CheckOutcome AlreadyPosted = new(
        "QuickPR reviewed this commit", "The review is on the pull request.");

    public async Task<SkipReason?> Run(Review review, CancellationToken cancellationToken)
    {
        await check.Start(review.Id, cancellationToken);
        var (skipReason, outcome) = await ReviewPullRequest(review, cancellationToken);
        await check.Complete(review.Id, outcome, cancellationToken);

        return skipReason;
    }

    private async Task<(SkipReason? SkipReason, CheckOutcome Outcome)> ReviewPullRequest(
        Review review, CancellationToken cancellationToken)
    {
        var target = await targets.Get(review.Id, cancellationToken);
        var repositorySettings = await settings.For(review.Id, cancellationToken);
        var fetched = await fetcher.Fetch(review, repositorySettings.IgnoredPaths, cancellationToken);
        if (fetched.SkipReason is { } skipReason)
        {
            await ExplainSkip(target, skipReason, cancellationToken);
            return Skipped(skipReason);
        }

        if (await poster.HasPosted(target, ReviewComposer.Marker(review.Id), cancellationToken))
        {
            return (null, AlreadyPosted);
        }

        var analysis = await analyzer.Analyze(review, fetched.Files, repositorySettings, cancellationToken);
        var posted = await postedFindings.On(review.PullRequestId, cancellationToken);
        Finding[] fresh = [.. analysis.Findings.Where(finding => !posted.Contains((finding.Path, finding.LineText)))];

        if (await fetcher.FindStaleness(target, review, cancellationToken) is { } stale)
        {
            return Skipped(stale);
        }

        var draft = ReviewComposer.Compose(
            review.Id, analysis, fresh, analysis.Findings.Count - fresh.Length, AddedLines(fetched.Files));
        if (!await poster.Post(target, review.HeadSha, draft.Body, draft.Comments, cancellationToken))
        {
            await poster.Post(target, review.HeadSha, draft.BodyWithoutComments, [], cancellationToken);
        }

        return (null, new CheckOutcome(draft.Title, draft.Body));
    }

    private static (SkipReason?, CheckOutcome) Skipped(SkipReason reason) =>
        (reason, new CheckOutcome("QuickPR did not review this commit", SkipNotice.CheckSummary(reason)));

    private async Task ExplainSkip(ReviewTarget target, SkipReason reason, CancellationToken cancellationToken)
    {
        if (SkipNotice.Compose(reason) is { } body
            && !await poster.HasCommented(target, SkipNotice.Marker(reason), cancellationToken))
        {
            await poster.Comment(target, body, cancellationToken);
        }
    }

    private static Dictionary<(string Path, int Line), string> AddedLines(IEnumerable<ReviewableFile> files) =>
        files
            .SelectMany(DiffChunker.Split)
            .SelectMany(chunk => chunk.AddedLines.Select(line => (Key: (chunk.Path, line.Key), line.Value)))
            .ToDictionary(line => line.Key, line => line.Value);
}
