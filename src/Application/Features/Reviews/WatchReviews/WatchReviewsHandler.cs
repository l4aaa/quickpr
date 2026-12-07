using QuickPR.Application.Features.Repositories.Shared;

namespace QuickPR.Application.Features.Reviews.WatchReviews;

public class WatchReviewsHandler(IRepositoryAccess access)
{
    public Task<bool> Handle(WatchReviewsQuery query, CancellationToken cancellationToken) =>
        access.CanAdminister(query.UserAccessToken, query.RepositoryId, cancellationToken);
}
