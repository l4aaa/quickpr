using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using QuickPR.Api.Security;

namespace QuickPR.Api.Features.Authentication.SignIn;

public class SignInController : ControllerBase
{
    [HttpGet("/api/auth/login")]
    public IActionResult Handle() =>
        Challenge(new AuthenticationProperties { RedirectUri = "/" }, GitHubAuthentication.Scheme);
}
