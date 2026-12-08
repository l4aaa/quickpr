using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuickPR.Api.Security;
using QuickPR.Application.Features.Repositories.ListRepositories;

namespace QuickPR.Api.Features.Repositories.ListRepositories;

public class ListRepositoriesController(
    ListRepositoriesHandler listRepositories,
    ILogger<ListRepositoriesController> logger) : ControllerBase
{
    [Authorize]
    [HttpGet("/api/repositories")]
    public async Task<ActionResult<IReadOnlyList<InstallationSummary>>> Handle() =>
        await this.AsGitHubUser(logger, async (accessToken, cancellationToken) =>
            Ok(await listRepositories.Handle(new ListRepositoriesQuery(accessToken), cancellationToken)));
}
