using QuickPR.Application.Reviews.QueueReview;

namespace QuickPR.Api.Webhooks.ReceiveGitHubWebhook;

public static class Endpoint
{
    public static void MapReceiveGitHubWebhook(this IEndpointRouteBuilder routes) =>
        routes.MapPost("/webhooks/github", Receive);

    private static async Task<IResult> Receive(
        HttpRequest request,
        IConfiguration configuration,
        QueueReviewHandler queueReview,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        var secret = configuration["GitHub:WebhookSecret"];
        if (string.IsNullOrEmpty(secret))
        {
            logger.LogError("GitHub:WebhookSecret is not configured");
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        using var body = new MemoryStream();
        await request.Body.CopyToAsync(body, cancellationToken);

        if (!GitHubSignature.IsValid(secret, body.ToArray(), request.Headers["X-Hub-Signature-256"].ToString()))
        {
            logger.LogWarning("Rejected webhook with an invalid signature");
            return Results.Unauthorized();
        }

        var eventName = request.Headers["X-GitHub-Event"].ToString();
        var deliveryId = request.Headers["X-GitHub-Delivery"].ToString();
        logger.LogInformation("Received webhook {Event}, delivery {Delivery}", eventName, deliveryId);

        if (eventName != "pull_request")
        {
            return Results.Accepted();
        }

        var pullRequestEvent = PullRequestEvent.Parse(body.ToArray());
        if (pullRequestEvent is null || deliveryId.Length == 0)
        {
            return Results.BadRequest();
        }

        if (!pullRequestEvent.RequestsReview)
        {
            return Results.Accepted();
        }

        var result = await queueReview.Handle(pullRequestEvent.ToCommand(deliveryId), cancellationToken);
        logger.LogInformation("Delivery {Delivery}: {Result}", deliveryId, result);

        return result == QueueReviewResult.Busy
            ? Results.StatusCode(StatusCodes.Status503ServiceUnavailable)
            : Results.Accepted();
    }
}
