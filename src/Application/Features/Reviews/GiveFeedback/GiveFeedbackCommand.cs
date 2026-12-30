namespace QuickPR.Application.Features.Reviews.GiveFeedback;

public record GiveFeedbackCommand(
    string UserAccessToken,
    long UserId,
    long RepositoryId,
    Guid FindingId,
    bool Helpful,
    string? Reason);
