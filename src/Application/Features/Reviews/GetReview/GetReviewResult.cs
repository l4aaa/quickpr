namespace QuickPR.Application.Features.Reviews.GetReview;

public record GetReviewResult(bool IsForbidden, ReviewDetails? Review);
