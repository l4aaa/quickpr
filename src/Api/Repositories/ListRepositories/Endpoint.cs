using Microsoft.AspNetCore.Authentication;
using QuickPR.Application.Repositories.ListRepositories;

namespace QuickPR.Api.Repositories.ListRepositories;

public static class Endpoint
{
    public static void MapListRepositories(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/repositories", List).RequireAuthorization();

    private static async Task<IResult> List(
        HttpContext context,
        ListRepositoriesHandler listRepositories,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        var accessToken = await context.GetTokenAsync("access_token");

        try
        {
            return Results.Ok(await listRepositories.Handle(new ListRepositoriesQuery(accessToken!), cancellationToken));
        }
        catch (UserAccessRejectedException)
        {
            await context.SignOutAsync();
            return Results.Unauthorized();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException
                                          && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Could not list repositories from GitHub");
            return Results.StatusCode(StatusCodes.Status502BadGateway);
        }
    }
}
