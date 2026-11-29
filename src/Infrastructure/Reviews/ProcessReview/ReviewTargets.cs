using Microsoft.EntityFrameworkCore;
using QuickPR.Application.Reviews.ProcessReview.Fetching;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Reviews.ProcessReview;

public class ReviewTargets(QuickPrDbContext db) : IReviewTargets
{
    public Task<ReviewTarget> Get(Guid reviewId, CancellationToken cancellationToken) =>
        (from review in db.Reviews
            join pullRequest in db.PullRequests on review.PullRequestId equals pullRequest.Id
            join repository in db.Repositories on pullRequest.RepositoryId equals repository.Id
            where review.Id == reviewId
            select new ReviewTarget(repository.InstallationId, repository.FullName, pullRequest.Number))
        .SingleAsync(cancellationToken);
}
