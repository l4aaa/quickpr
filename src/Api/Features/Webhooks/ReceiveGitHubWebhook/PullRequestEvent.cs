using System.Text.Json;
using QuickPR.Application.Features.Reviews.QueueReview;
using QuickPR.Domain.PullRequests;
using QuickPR.Domain.Repositories;

namespace QuickPR.Api.Features.Webhooks.ReceiveGitHubWebhook;

public record PullRequestEvent(
    string Action,
    PullRequestEvent.PullRequestData PullRequest,
    PullRequestEvent.RepositoryData Repository,
    PullRequestEvent.InstallationData Installation)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    public bool RequestsReview => Action is "opened" or "reopened" or "synchronize" or "ready_for_review";

    public static PullRequestEvent? Parse(byte[] body)
    {
        try
        {
            return JsonSerializer.Deserialize<PullRequestEvent>(body, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public QueueReviewCommand ToCommand(string deliveryId) => new(
        deliveryId,
        new Repository(Repository.Id, Repository.FullName, Installation.Id),
        new PullRequest(PullRequest.Id, Repository.Id, PullRequest.Number, PullRequest.Title),
        PullRequest.Head.Sha,
        IsOpen: PullRequest.State == "open",
        IsDraft: PullRequest.Draft,
        IsByBot: PullRequest.User.Type == "Bot");

    public record PullRequestData(long Id, int Number, string Title, string State, bool Draft, UserData User, HeadData Head);

    public record UserData(string Type);

    public record HeadData(string Sha);

    public record RepositoryData(long Id, string FullName);

    public record InstallationData(long Id);
}
