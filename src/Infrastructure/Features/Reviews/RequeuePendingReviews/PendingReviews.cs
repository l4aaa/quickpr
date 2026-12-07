using Microsoft.EntityFrameworkCore;
using QuickPR.Application.Features.Reviews.RequeuePendingReviews;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Features.Reviews.RequeuePendingReviews;

internal class PendingReviews(QuickPrDbContext db) : IPendingReviews
{
    public async Task<IReadOnlyList<Guid>> List(CancellationToken cancellationToken) =>
        await db.Reviews
            .Where(review => review.Status == ReviewStatus.Pending)
            .Select(review => review.Id)
            .ToListAsync(cancellationToken);

    public async Task MarkQueued(Guid reviewId, CancellationToken cancellationToken) =>
        await db.Reviews
            .Where(review => review.Id == reviewId && review.Status == ReviewStatus.Pending)
            .ExecuteUpdateAsync(
                update => update.SetProperty(review => review.Status, ReviewStatus.Queued), cancellationToken);
}
