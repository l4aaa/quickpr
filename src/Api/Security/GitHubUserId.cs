using System.Security.Claims;

namespace QuickPR.Api.Security;

public static class GitHubUserId
{
    public static long GitHubId(this ClaimsPrincipal user) =>
        long.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
