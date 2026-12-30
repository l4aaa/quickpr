using Microsoft.EntityFrameworkCore;
using QuickPR.Application.Features.Reviews.GetStatistics;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Features.Reviews.GetStatistics;

internal class ReviewStatistics(QuickPrDbContext db) : IReviewStatistics
{
    public async Task<IReadOnlyList<WeekStatistics>> Weeks(
        long repositoryId, DateOnly since, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<WeekStatistics>($"""
            SELECT date_trunc('week', review."FinishedAt" AT TIME ZONE 'UTC')::date AS "Week",
                   (COUNT(*) FILTER (WHERE review."Status" = {nameof(ReviewStatus.Completed)}))::int AS "Completed",
                   (COUNT(*) FILTER (WHERE review."Status" = {nameof(ReviewStatus.Skipped)}))::int AS "Skipped",
                   (COUNT(*) FILTER (WHERE review."Status" = {nameof(ReviewStatus.Failed)}))::int AS "Failed",
                   (AVG(EXTRACT(EPOCH FROM review."FinishedAt" - review."StartedAt"))
                       FILTER (WHERE review."Status" = {nameof(ReviewStatus.Completed)}))::int AS "AverageSeconds",
                   COALESCE(SUM(votes."Helpful"), 0)::int AS "Helpful",
                   COALESCE(SUM(votes."NotHelpful"), 0)::int AS "NotHelpful"
            FROM "Reviews" review
            JOIN "PullRequests" pull_request ON pull_request."Id" = review."PullRequestId"
            LEFT JOIN LATERAL (
                SELECT COUNT(*) FILTER (WHERE feedback."Helpful") AS "Helpful",
                       COUNT(*) FILTER (WHERE NOT feedback."Helpful") AS "NotHelpful"
                FROM "Findings" finding
                JOIN "FindingFeedback" feedback ON feedback."FindingId" = finding."Id"
                WHERE finding."ReviewId" = review."Id") votes ON TRUE
            WHERE pull_request."RepositoryId" = {repositoryId}
              AND review."Status" IN ({nameof(ReviewStatus.Completed)}, {nameof(ReviewStatus.Skipped)}, {nameof(ReviewStatus.Failed)})
              AND review."FinishedAt" >= {StartOf(since)}
            GROUP BY 1
            """).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<FindingCount>> Findings(
        long repositoryId, DateOnly since, CancellationToken cancellationToken)
    {
        var start = StartOf(since);

        return await (
                from finding in db.Findings
                join review in db.Reviews on finding.ReviewId equals review.Id
                join pullRequest in db.PullRequests on review.PullRequestId equals pullRequest.Id
                where pullRequest.RepositoryId == repositoryId
                      && review.Status == ReviewStatus.Completed
                      && review.FinishedAt >= start
                group finding by new { finding.Category, finding.Severity }
                into same
                select new FindingCount(same.Key.Category, same.Key.Severity, same.Count()))
            .ToListAsync(cancellationToken);
    }

    private static DateTimeOffset StartOf(DateOnly day) => new(day, TimeOnly.MinValue, TimeSpan.Zero);
}
