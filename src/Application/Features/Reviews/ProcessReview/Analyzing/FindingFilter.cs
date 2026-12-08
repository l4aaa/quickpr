using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;

public static class FindingFilter
{
    public const int MaxFindingsPerReview = 10;
    private const int MinQuoteCharacters = 3;
    private const int MaxTextCharacters = 1000;

    public static Finding? Anchor(Guid reviewId, DiffChunk chunk, ModelFinding finding)
    {
        if (!chunk.AddedLines.TryGetValue(finding.Line, out var lineText))
        {
            return null;
        }

        var quote = finding.Quote.Trim();
        var actual = lineText.Trim();
        var quotesTheLine = quote == actual
                            || (quote.Length >= MinQuoteCharacters && actual.Contains(quote, StringComparison.Ordinal));
        var message = Clean(finding.Message);
        if (actual.Length == 0 || !quotesTheLine || message is null)
        {
            return null;
        }

        return new Finding(Guid.CreateVersion7(), reviewId, chunk.Path, finding.Line, actual,
            finding.Category, finding.Severity, message, Clean(finding.Suggestion));
    }

    public static IReadOnlyList<Finding> Rank(IEnumerable<Finding> findings, Severity minimum) =>
    [
        .. findings
            .Where(finding => finding.Severity >= minimum)
            .OrderByDescending(finding => finding.Severity)
            .DistinctBy(finding => (finding.Path, finding.LineText))
            .Take(MaxFindingsPerReview)
    ];

    private static string? Clean(string? text)
    {
        var cleaned = text?.Replace("\0", "").Trim();
        if (string.IsNullOrEmpty(cleaned))
        {
            return null;
        }

        return cleaned.Length <= MaxTextCharacters ? cleaned : cleaned[..MaxTextCharacters];
    }
}
