using QuickPR.Application.Features.Repositories.Shared;

namespace QuickPR.Application.Features.Reviews.GetStatistics;

public class GetStatisticsHandler(IRepositoryAccess access, IReviewStatistics statistics, TimeProvider time)
{
    public const int Weeks = 12;
    private const int DaysPerWeek = 7;

    public async Task<RepositoryStatistics?> Handle(GetStatisticsQuery query, CancellationToken cancellationToken)
    {
        if (!await access.CanAdminister(query.UserAccessToken, query.RepositoryId, cancellationToken))
        {
            return null;
        }

        var first = Monday(DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime)).AddDays(-DaysPerWeek * (Weeks - 1));
        var active = (await statistics.Weeks(query.RepositoryId, first, cancellationToken))
            .ToDictionary(week => week.Week);

        return new RepositoryStatistics(
            [
                .. Enumerable.Range(0, Weeks)
                    .Select(index => first.AddDays(DaysPerWeek * index))
                    .Select(week => active.GetValueOrDefault(week) ?? new WeekStatistics(week, 0, 0, 0, null, 0, 0))
            ],
            await statistics.Findings(query.RepositoryId, first, cancellationToken));
    }

    private static DateOnly Monday(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % DaysPerWeek));
}
