using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuickPR.Api.Security;

namespace QuickPR.Api.Features.Authentication.GetCurrentUser;

public class GetCurrentUserController : ControllerBase
{
    [Authorize]
    [HttpGet("/api/auth/me")]
    public ActionResult<CurrentUserResponse> Handle() =>
        new CurrentUserResponse(User.GitHubId(), User.Identity!.Name!);
}
