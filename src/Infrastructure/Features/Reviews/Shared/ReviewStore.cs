using Microsoft.EntityFrameworkCore;
using QuickPR.Application.Features.Reviews.Shared;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Features.Reviews.Shared;

internal class ReviewStore(QuickPrDbContext db) : IReviewStore
{
    public Task<Review?> Find(Guid reviewId, CancellationToken cancellationToken) =>
        db.Reviews.SingleOrDefaultAsync(review => review.Id == reviewId, cancellationToken);

    public Task Save(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
