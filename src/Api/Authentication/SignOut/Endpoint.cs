using Microsoft.AspNetCore.Authentication;

namespace QuickPR.Api.Authentication.SignOut;

public static class Endpoint
{
    public static void MapSignOut(this IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/auth/logout", async (HttpContext context) =>
        {
            await context.SignOutAsync();
            return Results.NoContent();
        });
}
