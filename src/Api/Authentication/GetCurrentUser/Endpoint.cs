using System.Security.Claims;

namespace QuickPR.Api.Authentication.GetCurrentUser;

public static class Endpoint
{
    public static void MapGetCurrentUser(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/auth/me", (ClaimsPrincipal user) => Results.Ok(new CurrentUser(
                long.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!),
                user.Identity!.Name!)))
            .RequireAuthorization();

    private record CurrentUser(long Id, string Login);
}
