using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace QuickPR.Api.Features.Authentication.SignOut;

public class SignOutController : ControllerBase
{
    [HttpPost("/api/auth/logout")]
    public async Task<IActionResult> Handle()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }
}
