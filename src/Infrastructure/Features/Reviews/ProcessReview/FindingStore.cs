using Microsoft.EntityFrameworkCore;
using QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Features.Reviews.ProcessReview;

internal class FindingStore(QuickPrDbContext db) : IFindingStore
{
    public async Task Replace(Guid reviewId, IReadOnlyList<Finding> findings, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        await db.Findings.Where(finding => finding.ReviewId == reviewId).ExecuteDeleteAsync(cancellationToken);
        db.Findings.AddRange(findings);
        await db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }
}
