using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuickPR.Api.Security;
using QuickPR.Application.Features.Repositories.UpdateRepositorySettings;

namespace QuickPR.Api.Features.Repositories.UpdateRepositorySettings;

public class UpdateRepositorySettingsController(
    UpdateRepositorySettingsHandler updateSettings,
    ILogger<UpdateRepositorySettingsController> logger) : ControllerBase
{
    [Authorize]
    [HttpPut("/api/repositories/{repositoryId:long}/settings")]
    public async Task<ActionResult> Handle(long repositoryId, [FromBody] UpdateRepositorySettingsRequest? request)
    {
        if (!ModelState.IsValid || request is null)
        {
            return BadRequest();
        }

        return await this.AsGitHubUser(logger, async (accessToken, cancellationToken) =>
        {
            var command = new UpdateRepositorySettingsCommand(
                accessToken, repositoryId, request.Strictness, request.IgnoredPaths, request.CustomInstructions);

            return await updateSettings.Handle(command, cancellationToken) switch
            {
                UpdateRepositorySettingsResult.Updated => NoContent(),
                UpdateRepositorySettingsResult.Invalid => BadRequest(),
                _ => StatusCode(StatusCodes.Status403Forbidden)
            };
        });
    }
}
