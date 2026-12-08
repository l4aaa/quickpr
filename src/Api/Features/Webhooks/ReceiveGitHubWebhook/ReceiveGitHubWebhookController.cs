using Microsoft.AspNetCore.Mvc;
using QuickPR.Application.Features.Repositories.RecordInstalledRepositories;
using QuickPR.Application.Features.Reviews.QueueReview;

namespace QuickPR.Api.Features.Webhooks.ReceiveGitHubWebhook;

public class ReceiveGitHubWebhookController(
    IConfiguration configuration,
    QueueReviewHandler queueReview,
    RecordInstalledRepositoriesHandler recordInstalledRepositories,
    ILogger<ReceiveGitHubWebhookController> logger) : ControllerBase
{
    [HttpPost("/webhooks/github")]
    public async Task<IActionResult> Handle()
    {
        var cancellationToken = HttpContext.RequestAborted;
        var secret = configuration["GitHub:WebhookSecret"];
        if (string.IsNullOrEmpty(secret))
        {
            logger.LogError("GitHub:WebhookSecret is not configured");
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        using var body = new MemoryStream();
        await Request.Body.CopyToAsync(body, cancellationToken);

        if (!GitHubSignature.IsValid(secret, body.ToArray(), Request.Headers["X-Hub-Signature-256"].ToString()))
        {
            logger.LogWarning("Rejected webhook with an invalid signature");
            return Unauthorized();
        }

        var eventName = Request.Headers["X-GitHub-Event"].ToString();
        var deliveryId = Request.Headers["X-GitHub-Delivery"].ToString();
        logger.LogInformation("Received webhook {Event}, delivery {Delivery}", eventName, deliveryId);

        if (eventName is "installation" or "installation_repositories")
        {
            var installationEvent = InstallationEvent.Parse(body.ToArray());
            if (installationEvent is null)
            {
                return BadRequest();
            }

            await recordInstalledRepositories.Handle(installationEvent.ToCommand(), cancellationToken);
            return Accepted();
        }

        if (eventName != "pull_request")
        {
            return Accepted();
        }

        var pullRequestEvent = PullRequestEvent.Parse(body.ToArray());
        if (pullRequestEvent is null || deliveryId.Length == 0)
        {
            return BadRequest();
        }

        if (!pullRequestEvent.RequestsReview)
        {
            return Accepted();
        }

        var result = await queueReview.Handle(pullRequestEvent.ToCommand(deliveryId), cancellationToken);
        logger.LogInformation("Delivery {Delivery}: {Result}", deliveryId, result);

        return result == QueueReviewResult.Busy
            ? StatusCode(StatusCodes.Status503ServiceUnavailable)
            : Accepted();
    }
}
