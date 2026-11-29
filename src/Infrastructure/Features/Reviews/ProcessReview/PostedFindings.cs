using Microsoft.EntityFrameworkCore;
using QuickPR.Application.Features.Reviews.ProcessReview.Publishing;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Features.Reviews.ProcessReview;

internal class PostedFindings(QuickPrDbContext db) : IPostedFindings
{
    public async Task<IReadOnlySet<(string Path, string LineText)>> On(
        long pullRequestId, CancellationToken cancellationToken)
    {
        var posted = await (
                from finding in db.Findings
                join review in db.Reviews on finding.ReviewId equals review.Id
                where review.PullRequestId == pullRequestId && review.Status == ReviewStatus.Completed
                select new { finding.Path, finding.LineText })
            .ToListAsync(cancellationToken);

        return posted.Select(finding => (finding.Path, finding.LineText)).ToHashSet();
    }
}
