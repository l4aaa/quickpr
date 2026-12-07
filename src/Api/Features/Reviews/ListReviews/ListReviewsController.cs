using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuickPR.Api.Security;
using QuickPR.Application.Features.Reviews.ListReviews;

namespace QuickPR.Api.Features.Reviews.ListReviews;

public class ListReviewsController(
    ListReviewsHandler listReviews,
    ILogger<ListReviewsController> logger) : ControllerBase
{
    [Authorize]
    [HttpGet("/api/repositories/{repositoryId:long}/reviews")]
    public async Task<ActionResult<IReadOnlyList<ReviewSummary>>> Handle(long repositoryId) =>
        await this.AsGitHubUser(logger, async (accessToken, cancellationToken) =>
            await listReviews.Handle(new ListReviewsQuery(accessToken, repositoryId), cancellationToken)
                is { } reviews
                ? Ok(reviews)
                : StatusCode(StatusCodes.Status403Forbidden));
}
