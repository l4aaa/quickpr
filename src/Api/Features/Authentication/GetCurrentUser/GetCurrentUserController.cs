using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuickPR.Api.Features.Authentication.GetCurrentUser;

public class GetCurrentUserController : ControllerBase
{
    [Authorize]
    [HttpGet("/api/auth/me")]
    public ActionResult<CurrentUserResponse> Handle() =>
        new CurrentUserResponse(long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), User.Identity!.Name!);
}
