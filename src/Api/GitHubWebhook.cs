using System.Security.Cryptography;
using System.Text;

public static class GitHubWebhook
{
    public static void MapGitHubWebhook(this IEndpointRouteBuilder routes) =>
        routes.MapPost("/webhooks/github", Receive);

    private static async Task<IResult> Receive(HttpRequest request, IConfiguration configuration, ILogger<Program> logger)
    {
        var secret = configuration["GitHub:WebhookSecret"];
        if (string.IsNullOrEmpty(secret))
        {
            logger.LogError("GitHub:WebhookSecret is not configured");
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        using var body = new MemoryStream();
        await request.Body.CopyToAsync(body, request.HttpContext.RequestAborted);

        if (!HasValidSignature(secret, body.ToArray(), request.Headers["X-Hub-Signature-256"].ToString()))
        {
            logger.LogWarning("Rejected webhook with an invalid signature");
            return Results.Unauthorized();
        }

        logger.LogInformation("Received webhook {Event}, delivery {Delivery}",
            request.Headers["X-GitHub-Event"].ToString(), request.Headers["X-GitHub-Delivery"].ToString());
        return Results.Accepted();
    }

    private static bool HasValidSignature(string secret, byte[] body, string signature)
    {
        var expected = "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body));

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(signature));
    }
}
