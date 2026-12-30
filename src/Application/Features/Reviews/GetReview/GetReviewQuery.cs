namespace QuickPR.Application.Features.Reviews.GetReview;

public record GetReviewQuery(string UserAccessToken, long UserId, long RepositoryId, Guid ReviewId);
