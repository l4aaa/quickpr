using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuickPR.Application.Features.Repositories.GetInstallUrl;

namespace QuickPR.Api.Features.Repositories.GetInstallUrl;

public class GetInstallUrlController(
    GetInstallUrlHandler getInstallUrl,
    ILogger<GetInstallUrlController> logger) : ControllerBase
{
    [Authorize]
    [HttpGet("/api/app/install-url")]
    public async Task<ActionResult<InstallUrl>> Handle()
    {
        var cancellationToken = HttpContext.RequestAborted;
        try
        {
            return Ok(await getInstallUrl.Handle(new GetInstallUrlQuery(), cancellationToken));
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException
                                          && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Could not read the GitHub App's install URL");
            return StatusCode(StatusCodes.Status502BadGateway);
        }
    }
}
