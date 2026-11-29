using Microsoft.AspNetCore.Authentication;

namespace QuickPR.Api.Authentication.SignIn;

public static class Endpoint
{
    public static void MapSignIn(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/auth/login", () =>
            Results.Challenge(new AuthenticationProperties { RedirectUri = "/" }, [GitHubAuthentication.Scheme]));
}
