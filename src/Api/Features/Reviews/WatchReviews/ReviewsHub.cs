using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using QuickPR.Application.Features.Repositories.Shared;
using QuickPR.Application.Features.Reviews.WatchReviews;

namespace QuickPR.Api.Features.Reviews.WatchReviews;

[Authorize]
public class ReviewsHub(WatchReviewsHandler watchReviews) : Hub
{
    public const string Path = "/hubs/reviews";
    public const string ProgressEvent = "progress";

    public static string Group(long repositoryId) => $"repository:{repositoryId}";

    public async Task<bool> Watch(long repositoryId)
    {
        var accessToken = await Context.GetHttpContext()!.GetTokenAsync("access_token");
        try
        {
            if (!await watchReviews.Handle(new WatchReviewsQuery(accessToken!, repositoryId), Context.ConnectionAborted))
            {
                return false;
            }
        }
        catch (UserAccessRejectedException)
        {
            return false;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, Group(repositoryId), Context.ConnectionAborted);
        return true;
    }
}
