namespace QuickPR.Api.Features.Reviews.GiveFeedback;

public record GiveFeedbackRequest(bool Helpful, string? Reason = null);
