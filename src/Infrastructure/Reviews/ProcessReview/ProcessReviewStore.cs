using Microsoft.EntityFrameworkCore;
using QuickPR.Application.Reviews.ProcessReview;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Reviews.ProcessReview;

public class ProcessReviewStore(QuickPrDbContext db) : IProcessReviewStore
{
    public Task<Review?> Find(Guid reviewId, CancellationToken cancellationToken) =>
        db.Reviews.SingleOrDefaultAsync(review => review.Id == reviewId, cancellationToken);

    public Task Save(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
