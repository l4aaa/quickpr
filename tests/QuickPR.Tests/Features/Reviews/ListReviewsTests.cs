using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using QuickPR.Domain.PullRequests;
using QuickPR.Domain.Repositories;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class ListReviewsTests(ApiFixture api)
{
    private readonly long _id = Random.Shared.NextInt64(1, long.MaxValue);
    private readonly FakeGitHub _github = new();

    private string Reviews => $"/api/repositories/{_id}/reviews";

    [Fact]
    public async Task Requires_sign_in()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _github.CreateClient(api).GetAsync(Reviews)).StatusCode);
    }

    [Fact]
    public async Task Is_forbidden_without_admin_rights()
    {
        GivenAdmin(false);
        await GivenReviews();

        Assert.Equal(HttpStatusCode.Forbidden, (await (await SignedInClient()).GetAsync(Reviews)).StatusCode);
    }

    [Fact]
    public async Task Lists_the_newest_reviews_first_with_their_findings_and_times()
    {
        GivenAdmin(true);
        var (older, newer) = await GivenReviews();

        var reviews = await (await SignedInClient()).GetFromJsonAsync<JsonElement>(Reviews);

        Assert.Equal(
            $$"""[{"id":"{{newer}}","pullRequestNumber":8,"pullRequestTitle":"Second","headSha":"sha-2","status":"running","skipReason":null,"findings":0,"startedAt":"2026-12-07T10:05:00+00:00","finishedAt":null},{"id":"{{older}}","pullRequestNumber":7,"pullRequestTitle":"First","headSha":"sha-1","status":"skipped","skipReason":"tooManyFiles","findings":2,"startedAt":"2026-12-07T10:00:00+00:00","finishedAt":"2026-12-07T10:00:42+00:00"}]""",
            reviews.GetRawText());
    }

    [Fact]
    public async Task Leaves_out_reviews_of_other_repositories()
    {
        GivenAdmin(true);

        var reviews = await (await SignedInClient()).GetFromJsonAsync<JsonElement>(Reviews);

        Assert.Equal("[]", reviews.GetRawText());
    }

    private async Task<(Guid Older, Guid Newer)> GivenReviews()
    {
        var start = new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);
        var older = new Review(Guid.CreateVersion7(start), _id, "sha-1");
        older.Start(start);
        older.Skip(SkipReason.TooManyFiles, start.AddSeconds(42));
        var newer = new Review(Guid.CreateVersion7(start.AddMinutes(5)), Random.Shared.NextInt64(1, long.MaxValue), "sha-2");
        newer.Start(start.AddMinutes(5));

        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickPrDbContext>();
        db.Add(new Repository(_id, "owner/repo", 1));
        db.Add(new PullRequest(_id, _id, 7, "First"));
        db.Add(new PullRequest(newer.PullRequestId, _id, 8, "Second"));
        db.AddRange(older, newer);
        db.AddRange(Enumerable.Range(1, 2).Select(line => new Finding(Guid.CreateVersion7(), older.Id, "a.py", line,
            $"x = {line}", FindingCategory.Bug, Severity.High, "Message", null)));
        await db.SaveChangesAsync();

        return (older.Id, newer.Id);
    }

    private void GivenAdmin(bool admin) =>
        _github.ApiResponses[$"https://api.github.com/repositories/{_id}"] = (HttpStatusCode.OK,
            JsonSerializer.Serialize(new { id = _id, permissions = new { admin } }));

    private async Task<HttpClient> SignedInClient()
    {
        var client = _github.CreateClient(api);
        await FakeGitHub.SignIn(client);

        return client;
    }
}
