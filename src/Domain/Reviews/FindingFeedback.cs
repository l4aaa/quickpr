namespace QuickPR.Domain.Reviews;

public class FindingFeedback(Guid findingId, long userId, bool helpful, string? reason)
{
    public const int MaxReasonCharacters = 500;

    public Guid FindingId { get; private set; } = findingId;

    public long UserId { get; private set; } = userId;

    public bool Helpful { get; private set; } = helpful;

    public string? Reason { get; private set; } = reason;

    public static FindingFeedback? Create(Guid findingId, long userId, bool helpful, string? reason)
    {
        var trimmed = reason?.Trim();
        if (trimmed?.Length > MaxReasonCharacters || trimmed?.Any(char.IsControl) == true)
        {
            return null;
        }

        return new FindingFeedback(findingId, userId, helpful, string.IsNullOrEmpty(trimmed) ? null : trimmed);
    }
}
