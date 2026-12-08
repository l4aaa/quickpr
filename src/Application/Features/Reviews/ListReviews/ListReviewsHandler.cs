using QuickPR.Application.Features.Repositories.Shared;

namespace QuickPR.Application.Features.Reviews.ListReviews;

public class ListReviewsHandler(IRepositoryAccess access, IReviewList reviews)
{
    public const int MaxReviews = 50;

    public async Task<IReadOnlyList<ReviewSummary>?> Handle(ListReviewsQuery query, CancellationToken cancellationToken)
    {
        if (!await access.CanAdminister(query.UserAccessToken, query.RepositoryId, cancellationToken))
        {
            return null;
        }

        return await reviews.Latest(query.RepositoryId, MaxReviews, cancellationToken);
    }
}
