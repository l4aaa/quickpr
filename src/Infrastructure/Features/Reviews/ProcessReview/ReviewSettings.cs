using Microsoft.EntityFrameworkCore;
using QuickPR.Application.Features.Reviews.ProcessReview;
using QuickPR.Domain.Repositories;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Features.Reviews.ProcessReview;

internal class ReviewSettings(QuickPrDbContext db) : IReviewSettings
{
    public async Task<RepositorySettings> For(Guid reviewId, CancellationToken cancellationToken)
    {
        var repositoryId = await (
                from review in db.Reviews
                join pullRequest in db.PullRequests on review.PullRequestId equals pullRequest.Id
                where review.Id == reviewId
                select pullRequest.RepositoryId)
            .SingleAsync(cancellationToken);

        return await db.RepositorySettings.AsNoTracking()
                   .SingleOrDefaultAsync(settings => settings.RepositoryId == repositoryId, cancellationToken)
               ?? new RepositorySettings(repositoryId);
    }
}
