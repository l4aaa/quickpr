using QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;
using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.ProcessReview.Publishing;

public static class ReviewComposer
{
    public static string Marker(Guid reviewId) => $"<!-- quickpr-review:{reviewId} -->";

    public static ReviewDraft Compose(
        Guid reviewId,
        AnalysisResult analysis,
        IReadOnlyList<Finding> findings,
        int repeats,
        IReadOnlyDictionary<(string Path, int Line), string> addedLines)
    {
        var summary = Summary(reviewId, analysis, findings.Count, repeats);
        ReviewComment[] comments =
        [
            .. findings.Select(finding => new ReviewComment(
                finding.Path, finding.Line, Comment(finding, addedLines.GetValueOrDefault((finding.Path, finding.Line)))))
        ];
        var withoutComments = findings.Count == 0
            ? summary
            : $"{summary}\n\nGitHub did not accept the inline comments, so the findings are listed here:\n\n"
              + string.Join('\n', findings.Select(finding =>
                  $"- {UntrustedText.Escape(finding.Path)}, line {finding.Line}: {Heading(finding)} {UntrustedText.Escape(finding.Message)}"));

        return new ReviewDraft(Found(findings.Count, repeats), summary, comments, withoutComments);
    }

    private static string Found(int count, int repeats) => count switch
    {
        0 when repeats > 0 => "QuickPR found no new problems.",
        0 => "QuickPR found no problems.",
        1 => "QuickPR found 1 possible problem.",
        _ => $"QuickPR found {count} possible problems."
    };

    private static string Summary(Guid reviewId, AnalysisResult analysis, int count, int repeats)
    {
        var parts = analysis.ReviewedChunks + analysis.FailedChunks + analysis.OmittedChunks;
        string?[] notes =
        [
            analysis.FailedChunks > 0 ? $"{analysis.FailedChunks} of {parts} parts of the diff could not be reviewed." : null,
            analysis.OmittedChunks > 0 ? $"{analysis.OmittedChunks} of {parts} parts of the diff {WasOrWere(analysis.OmittedChunks)} not reviewed because of the size and time limits." : null,
            analysis.RejectedFindings > 0 ? $"{Findings(analysis.RejectedFindings)} dropped because {ItWasOrTheyWere(analysis.RejectedFindings)} malformed, over the limit of {ModelResponse.MaxFindingsPerChunk} per part, or did not match a changed line." : null,
            repeats > 0 ? $"{Findings(repeats)} left out because {ItWasOrTheyWere(repeats)} already posted on {(repeats == 1 ? "an unchanged line" : "unchanged lines")}." : null
        ];

        return string.Join('\n',
        [
            Marker(reviewId),
            $"{Found(count, repeats)} Comments come from a small local model and can be wrong.",
            .. notes.OfType<string>().Select(note => $"- {note}")
        ]);
    }

    private static string WasOrWere(int count) => count == 1 ? "was" : "were";

    private static string ItWasOrTheyWere(int count) => count == 1 ? "it was" : "they were";

    private static string Findings(int count) => count == 1 ? "1 finding was" : $"{count} findings were";

    private static string Comment(Finding finding, string? originalLine)
    {
        var comment = $"{Heading(finding)}\n\n{UntrustedText.Escape(finding.Message)}";
        if (finding.Suggestion is null)
        {
            return comment;
        }

        return originalLine is not null && UntrustedText.SuggestedLine(finding.Suggestion, originalLine) is { } line
            ? $"{comment}\n\n```suggestion\n{line}\n```"
            : $"{comment}\n\nSuggestion: {UntrustedText.Escape(finding.Suggestion)}";
    }

    private static string Heading(Finding finding) =>
        $"**{finding.Category}, {finding.Severity.ToString().ToLowerInvariant()} severity**";
}

public record ReviewDraft(
    string Title, string Body, IReadOnlyList<ReviewComment> Comments, string BodyWithoutComments);

public record ReviewComment(string Path, int Line, string Body);
