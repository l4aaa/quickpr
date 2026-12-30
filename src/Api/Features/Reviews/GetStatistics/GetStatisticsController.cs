using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuickPR.Api.Security;
using QuickPR.Application.Features.Reviews.GetStatistics;

namespace QuickPR.Api.Features.Reviews.GetStatistics;

public class GetStatisticsController(
    GetStatisticsHandler getStatistics,
    ILogger<GetStatisticsController> logger) : ControllerBase
{
    [Authorize]
    [HttpGet("/api/repositories/{repositoryId:long}/statistics")]
    public async Task<ActionResult<RepositoryStatistics>> Handle(long repositoryId) =>
        await this.AsGitHubUser(logger, async (accessToken, cancellationToken) =>
            await getStatistics.Handle(new GetStatisticsQuery(accessToken, repositoryId), cancellationToken)
                is { } statistics
                ? Ok(statistics)
                : StatusCode(StatusCodes.Status403Forbidden));
}
