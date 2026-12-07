using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using QuickPR.Application.Features.Repositories.Shared;

namespace QuickPR.Api.Security;

public static class GitHubUserRequests
{
    public static async Task<ActionResult> AsGitHubUser(
        this ControllerBase controller, ILogger logger, Func<string, CancellationToken, Task<ActionResult>> call)
    {
        var context = controller.HttpContext;
        var cancellationToken = context.RequestAborted;
        var accessToken = await context.GetTokenAsync("access_token");

        try
        {
            return await call(accessToken!, cancellationToken);
        }
        catch (UserAccessRejectedException)
        {
            await context.SignOutAsync();
            return controller.Unauthorized();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException
                                          && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Could not reach GitHub as the signed-in user");
            return controller.StatusCode(StatusCodes.Status502BadGateway);
        }
    }
}
