using Microsoft.EntityFrameworkCore;
using QuickPR.Application.Reviews.FailReview;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Reviews.FailReview;

public class FailReviewStore(QuickPrDbContext db) : IFailReviewStore
{
    public Task<Review?> Find(Guid reviewId, CancellationToken cancellationToken) =>
        db.Reviews.SingleOrDefaultAsync(review => review.Id == reviewId, cancellationToken);

    public Task Save(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
