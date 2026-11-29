using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuickPR.Application.Features.Repositories.ListRepositories;

namespace QuickPR.Api.Features.Repositories.ListRepositories;

public class ListRepositoriesController(
    ListRepositoriesHandler listRepositories,
    ILogger<ListRepositoriesController> logger) : ControllerBase
{
    [Authorize]
    [HttpGet("/api/repositories")]
    public async Task<ActionResult<IReadOnlyList<RepositorySummary>>> Handle()
    {
        var cancellationToken = HttpContext.RequestAborted;
        var accessToken = await HttpContext.GetTokenAsync("access_token");

        try
        {
            return Ok(await listRepositories.Handle(new ListRepositoriesQuery(accessToken!), cancellationToken));
        }
        catch (UserAccessRejectedException)
        {
            await HttpContext.SignOutAsync();
            return Unauthorized();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException
                                          && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Could not list repositories from GitHub");
            return StatusCode(StatusCodes.Status502BadGateway);
        }
    }
}
