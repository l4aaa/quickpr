using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuickPR.Api.Security;
using QuickPR.Application.Features.Reviews.GetReview;

namespace QuickPR.Api.Features.Reviews.GetReview;

public class GetReviewController(GetReviewHandler getReview, ILogger<GetReviewController> logger) : ControllerBase
{
    [Authorize]
    [HttpGet("/api/repositories/{repositoryId:long}/reviews/{reviewId:guid}")]
    public async Task<ActionResult<ReviewDetails>> Handle(long repositoryId, Guid reviewId) =>
        await this.AsGitHubUser(logger, async (accessToken, cancellationToken) =>
            await getReview.Handle(
                    new GetReviewQuery(accessToken, User.GitHubId(), repositoryId, reviewId), cancellationToken) switch
                {
                    { IsForbidden: true } => StatusCode(StatusCodes.Status403Forbidden),
                    { Review: { } review } => Ok(review),
                    _ => NotFound()
                });
}
