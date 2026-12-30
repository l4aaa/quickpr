using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using QuickPR.Domain.PullRequests;
using QuickPR.Domain.Repositories;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class FindingFeedbackTests(ApiFixture api)
{
    private const string NoFeedback = "null";

    private readonly long _id = Random.Shared.NextInt64(1, long.MaxValue);
    private readonly Guid _reviewId = Guid.CreateVersion7();
    private readonly Guid _findingId = Guid.CreateVersion7();
    private readonly FakeGitHub _github = new();

    private string Review => $"/api/repositories/{_id}/reviews/{_reviewId}";

    private string Feedback => $"/api/repositories/{_id}/findings/{_findingId}/feedback";

    [Fact]
    public async Task Requires_sign_in()
    {
        var client = _github.CreateClient(api);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Review)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Give(client, helpful: true)).StatusCode);
    }

    [Fact]
    public async Task Is_forbidden_without_admin_rights()
    {
        GivenAdmin(false);
        await GivenReview();
        var client = await SignedInClient();

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Review)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Give(client, helpful: true)).StatusCode);
        GivenAdmin(true);
        Assert.Equal(NoFeedback, await SavedFeedback(client));
    }

    [Fact]
    public async Task Shows_the_findings_of_a_completed_review()
    {
        GivenAdmin(true);
        await GivenReview();

        var review = await (await SignedInClient()).GetFromJsonAsync<JsonElement>(Review);

        Assert.Equal(
            $$"""{"pullRequestNumber":7,"pullRequestTitle":"Title","headSha":"head","findings":[{"id":"{{_findingId}}","path":"a.py","line":3,"lineText":"x = 1","category":"bug","severity":"high","message":"Message","suggestion":"x = 2","feedback":null}]}""",
            review.GetRawText());
    }

    [Fact]
    public async Task Saves_feedback_and_replaces_it_when_given_again()
    {
        GivenAdmin(true);
        await GivenReview();
        var client = await SignedInClient();

        var response = await Give(client, helpful: false, "  Already validated above.  ");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("""{"helpful":false,"reason":"Already validated above."}""", await SavedFeedback(client));

        await Give(client, helpful: true, " ");
        Assert.Equal("""{"helpful":true,"reason":null}""", await SavedFeedback(client));
    }

    [Fact]
    public async Task Does_not_show_feedback_of_other_users()
    {
        GivenAdmin(true);
        await GivenReview();
        await Save(new FindingFeedback(_findingId, userId: 7, helpful: true, reason: "Not yours"));
        var client = await SignedInClient();

        Assert.Equal(NoFeedback, await SavedFeedback(client));
    }

    [Fact]
    public async Task A_finding_of_another_repository_is_not_found()
    {
        var other = Random.Shared.NextInt64(1, long.MaxValue);
        GivenAdmin(true, other);
        GivenAdmin(true);
        await GivenReview();
        var client = await SignedInClient();

        Assert.Equal(HttpStatusCode.NotFound,
            (await client.GetAsync($"/api/repositories/{other}/reviews/{_reviewId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync(
            $"/api/repositories/{other}/findings/{_findingId}/feedback", new { helpful = true })).StatusCode);
        Assert.Equal(NoFeedback, await SavedFeedback(client));
    }

    [Fact]
    public async Task An_unfinished_review_is_not_found()
    {
        GivenAdmin(true);
        await GivenReview(completed: false);
        var client = await SignedInClient();

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(Review)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Give(client, helpful: true)).StatusCode);
    }

    public static TheoryData<string> InvalidBodies => new()
    {
        "{}",
        """{"helpful":null}""",
        """{"helpful":true,"reason":"a\u0000b"}""",
        $$"""{"helpful":true,"reason":"{{new string('a', FindingFeedback.MaxReasonCharacters + 1)}}"}""",
        "not json"
    };

    [Theory]
    [MemberData(nameof(InvalidBodies))]
    public async Task Rejects_invalid_feedback(string body)
    {
        GivenAdmin(true);
        await GivenReview();
        var client = await SignedInClient();

        var response = await client.PutAsync(Feedback, new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(NoFeedback, await SavedFeedback(client));
    }

    private async Task GivenReview(bool completed = true)
    {
        var review = new Review(_reviewId, _id, "head");
        review.Start(DateTimeOffset.UtcNow);
        if (completed)
        {
            review.Complete(DateTimeOffset.UtcNow);
        }

        await Save(
            new Repository(_id, "owner/repo", 1),
            new PullRequest(_id, _id, 7, "Title"),
            review,
            new Finding(_findingId, _reviewId, "a.py", 3, "x = 1",
                FindingCategory.Bug, Severity.High, "Message", "x = 2"));
    }

    private async Task Save(params object[] entities)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickPrDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }

    private void GivenAdmin(bool admin, long? repositoryId = null) =>
        _github.ApiResponses[$"https://api.github.com/repositories/{repositoryId ?? _id}"] = (HttpStatusCode.OK,
            JsonSerializer.Serialize(new { id = repositoryId ?? _id, permissions = new { admin } }));

    private async Task<HttpClient> SignedInClient()
    {
        var client = _github.CreateClient(api);
        await FakeGitHub.SignIn(client);

        return client;
    }

    private Task<HttpResponseMessage> Give(HttpClient client, bool helpful, string? reason = null) =>
        client.PutAsJsonAsync(Feedback, new { helpful, reason });

    private async Task<string> SavedFeedback(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>(Review))
        .GetProperty("findings")[0].GetProperty("feedback").GetRawText();
}
