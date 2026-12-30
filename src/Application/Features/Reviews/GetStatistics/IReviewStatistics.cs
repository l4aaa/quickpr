using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.GetStatistics;

public interface IReviewStatistics
{
    Task<IReadOnlyList<WeekStatistics>> Weeks(long repositoryId, DateOnly since, CancellationToken cancellationToken);

    Task<IReadOnlyList<FindingCount>> Findings(long repositoryId, DateOnly since, CancellationToken cancellationToken);
}

public record RepositoryStatistics(IReadOnlyList<WeekStatistics> Weeks, IReadOnlyList<FindingCount> Findings);

public record WeekStatistics(
    DateOnly Week,
    int Completed,
    int Skipped,
    int Failed,
    int? AverageSeconds,
    int Helpful,
    int NotHelpful);

public record FindingCount(FindingCategory Category, Severity Severity, int Count);
