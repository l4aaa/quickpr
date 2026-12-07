using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuickPR.Api.Security;
using QuickPR.Application.Features.Repositories.GetRepositorySettings;

namespace QuickPR.Api.Features.Repositories.GetRepositorySettings;

public class GetRepositorySettingsController(
    GetRepositorySettingsHandler getSettings,
    ILogger<GetRepositorySettingsController> logger) : ControllerBase
{
    [Authorize]
    [HttpGet("/api/repositories/{repositoryId:long}/settings")]
    public async Task<ActionResult<RepositorySettingsView>> Handle(long repositoryId) =>
        await this.AsGitHubUser(logger, async (accessToken, cancellationToken) =>
            await getSettings.Handle(new GetRepositorySettingsQuery(accessToken, repositoryId), cancellationToken)
                is { } settings
                ? Ok(settings)
                : StatusCode(StatusCodes.Status403Forbidden));
}
