namespace QuickPR.Domain.Reviews;

public class Finding(
    Guid id,
    Guid reviewId,
    string path,
    int line,
    string lineText,
    FindingCategory category,
    Severity severity,
    string message,
    string? suggestion)
{
    public Guid Id { get; private set; } = id;

    public Guid ReviewId { get; private set; } = reviewId;

    public string Path { get; private set; } = path;

    public int Line { get; private set; } = line;

    public string LineText { get; private set; } = lineText;

    public FindingCategory Category { get; private set; } = category;

    public Severity Severity { get; private set; } = severity;

    public string Message { get; private set; } = message;

    public string? Suggestion { get; private set; } = suggestion;
}
