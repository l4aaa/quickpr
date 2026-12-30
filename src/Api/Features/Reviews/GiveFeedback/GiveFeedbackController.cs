using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuickPR.Api.Security;
using QuickPR.Application.Features.Reviews.GiveFeedback;

namespace QuickPR.Api.Features.Reviews.GiveFeedback;

public class GiveFeedbackController(
    GiveFeedbackHandler giveFeedback,
    ILogger<GiveFeedbackController> logger) : ControllerBase
{
    [Authorize]
    [HttpPut("/api/repositories/{repositoryId:long}/findings/{findingId:guid}/feedback")]
    public async Task<ActionResult> Handle(
        long repositoryId, Guid findingId, [FromBody] GiveFeedbackRequest? request)
    {
        if (!ModelState.IsValid || request is null)
        {
            return BadRequest();
        }

        return await this.AsGitHubUser(logger, async (accessToken, cancellationToken) =>
        {
            var command = new GiveFeedbackCommand(
                accessToken, User.GitHubId(), repositoryId, findingId, request.Helpful, request.Reason);

            return await giveFeedback.Handle(command, cancellationToken) switch
            {
                GiveFeedbackResult.Saved => NoContent(),
                GiveFeedbackResult.Invalid => BadRequest(),
                GiveFeedbackResult.NotFound => NotFound(),
                _ => StatusCode(StatusCodes.Status403Forbidden)
            };
        });
    }
}
