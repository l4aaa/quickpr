using QuickPR.Application.Features.Repositories.Shared;

namespace QuickPR.Application.Features.Reviews.GetReview;

public class GetReviewHandler(IRepositoryAccess access, IReviewDetails reviews)
{
    public async Task<GetReviewResult> Handle(GetReviewQuery query, CancellationToken cancellationToken)
    {
        if (!await access.CanAdminister(query.UserAccessToken, query.RepositoryId, cancellationToken))
        {
            return new GetReviewResult(IsForbidden: true, Review: null);
        }

        return new GetReviewResult(IsForbidden: false, await reviews.FindCompleted(
            query.RepositoryId, query.ReviewId, query.UserId, cancellationToken));
    }
}
