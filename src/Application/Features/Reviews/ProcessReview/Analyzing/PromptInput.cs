using System.Text;

namespace QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;

public static class PromptInput
{
    private const string NotesTag = "repository-notes";
    private const string FeedbackTag = "past-feedback";
    private const int MaxExampleCharacters = 200;

    public static string Compose(string? customInstructions, IReadOnlyList<FeedbackExample> examples, DiffChunk chunk)
    {
        var input = new StringBuilder();
        if (customInstructions is not null)
        {
            input.Append(Fence(NotesTag, customInstructions));
        }

        if (examples.Count > 0)
        {
            input.Append(Fence(FeedbackTag, string.Join('\n', examples.Select(Describe))));
        }

        return input.Append($"File: {chunk.Path}\n\n{chunk.Text}").ToString();
    }

    private static string Describe(FeedbackExample example)
    {
        var verdict = example.Helpful ? "Helpful" : "Not helpful";
        var reason = example.Reason is null ? "" : $" Reason: {OneLine(example.Reason)}";

        return $"- {verdict}. Code: {OneLine(example.LineText)} Finding: {OneLine(example.Message)}{reason}";
    }

    private static string OneLine(string text)
    {
        var line = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        return line.Length <= MaxExampleCharacters ? line : line[..MaxExampleCharacters];
    }

    private static string Fence(string tag, string untrusted)
    {
        var text = new string([.. untrusted.Where(c => c == '\n' || !char.IsControl(c))]);
        while (ContainsTag(text, NotesTag) || ContainsTag(text, FeedbackTag))
        {
            text = text
                .Replace(NotesTag, "", StringComparison.OrdinalIgnoreCase)
                .Replace(FeedbackTag, "", StringComparison.OrdinalIgnoreCase);
        }

        return $"<{tag}>\n{text}\n</{tag}>\n\n";
    }

    private static bool ContainsTag(string text, string tag) => text.Contains(tag, StringComparison.OrdinalIgnoreCase);
}
