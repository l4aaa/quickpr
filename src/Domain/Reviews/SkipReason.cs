namespace QuickPR.Domain.Reviews;

public enum SkipReason
{
    Closed,
    Outdated,
    TooManyFiles,
    TooManyLines,
    NothingToReview,
    Draft,
    ByBot
}
