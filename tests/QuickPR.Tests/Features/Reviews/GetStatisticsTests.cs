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
public class GetStatisticsTests(ApiFixture api)
{
    private static readonly DateTimeOffset ThisMonday = Monday(DateTimeOffset.UtcNow);

    private readonly long _id = Random.Shared.NextInt64(1, long.MaxValue);
    private readonly FakeGitHub _github = new();
    private int _commits;

    private string Statistics => $"/api/repositories/{_id}/statistics";

    [Fact]
    public async Task Requires_sign_in()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _github.CreateClient(api).GetAsync(Statistics)).StatusCode);
    }

    [Fact]
    public async Task Is_forbidden_without_admin_rights()
    {
        GivenAdmin(false);

        Assert.Equal(HttpStatusCode.Forbidden, (await (await SignedInClient()).GetAsync(Statistics)).StatusCode);
    }

    [Fact]
    public async Task Counts_reviews_and_votes_in_the_week_the_review_finished()
    {
        GivenAdmin(true);
        var lastWeek = ThisMonday.AddDays(-7);
        var bug = NewFinding(FindingCategory.Bug, Severity.High);
        var secondBug = NewFinding(FindingCategory.Bug, Severity.High);
        var security = NewFinding(FindingCategory.Security, Severity.Low);
        await Save(_id,
            (Finished(lastWeek, 10, review => review.Complete), [bug, secondBug]),
            (Finished(ThisMonday.AddSeconds(-1), 30, review => review.Complete), [security]),
            (Finished(lastWeek, 500, review => at => review.Skip(SkipReason.Draft, at)), []),
            (Finished(ThisMonday.AddDays(-14), 5, review => review.Fail), [NewFinding(FindingCategory.Bug, Severity.Low)]),
            (Finished(ThisMonday.AddDays(-7 * 12), 5, review => review.Complete), [NewFinding(FindingCategory.Bug, Severity.Low)]));
        await SaveVotes((bug, 1, true), (bug, 2, false), (security, 1, false));
        await Save(Random.Shared.NextInt64(1, long.MaxValue),
            (Finished(lastWeek, 10, review => review.Complete), [NewFinding(FindingCategory.Bug, Severity.High)]));

        var statistics = await Get();

        var weeks = statistics.GetProperty("weeks").EnumerateArray().Select(week => week.GetRawText()).ToArray();
        Assert.Equal(12, weeks.Length);
        Assert.Equal(Week(-11, "0,\"skipped\":0,\"failed\":0,\"averageSeconds\":null,\"helpful\":0,\"notHelpful\":0"), weeks[0]);
        Assert.Equal(Week(-2, "0,\"skipped\":0,\"failed\":1,\"averageSeconds\":null,\"helpful\":0,\"notHelpful\":0"), weeks[9]);
        Assert.Equal(Week(-1, "2,\"skipped\":1,\"failed\":0,\"averageSeconds\":20,\"helpful\":1,\"notHelpful\":2"), weeks[10]);
        Assert.Equal(Week(0, "0,\"skipped\":0,\"failed\":0,\"averageSeconds\":null,\"helpful\":0,\"notHelpful\":0"), weeks[11]);
        Assert.Equal(
            ["""{"category":"bug","severity":"high","count":2}""", """{"category":"security","severity":"low","count":1}"""],
            statistics.GetProperty("findings").EnumerateArray().Select(count => count.GetRawText()).Order());
    }

    private static string Week(int offset, string counts) =>
        $$"""{"week":"{{ThisMonday.AddDays(7 * offset):yyyy-MM-dd}}","completed":{{counts}}}""";

    private static DateTimeOffset Monday(DateTimeOffset now)
    {
        var today = new DateTimeOffset(now.Date, TimeSpan.Zero);

        return today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
    }

    private Review Finished(DateTimeOffset at, int seconds, Func<Review, Action<DateTimeOffset>> finish)
    {
        var review = new Review(Guid.CreateVersion7(), 0, $"sha-{_commits++}");
        review.Start(at.AddSeconds(-seconds));
        finish(review)(at);

        return review;
    }

    private static Finding NewFinding(FindingCategory category, Severity severity) =>
        new(Guid.CreateVersion7(), Guid.Empty, "a.py", 1, "x = 1", category, severity, "Message", null);

    private async Task Save(long repositoryId, params (Review Review, Finding[] Findings)[] reviews)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickPrDbContext>();
        db.AddRange(new Repository(repositoryId, "owner/repo", 1), new PullRequest(repositoryId, repositoryId, 7, "Title"));
        foreach (var (review, findings) in reviews)
        {
            db.Add(review).Property(r => r.PullRequestId).CurrentValue = repositoryId;
            foreach (var finding in findings)
            {
                db.Add(finding).Property(f => f.ReviewId).CurrentValue = review.Id;
            }
        }

        await db.SaveChangesAsync();
    }

    private async Task SaveVotes(params (Finding Finding, long UserId, bool Helpful)[] votes)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickPrDbContext>();
        db.AddRange(votes.Select(vote => new FindingFeedback(vote.Finding.Id, vote.UserId, vote.Helpful, null)));
        await db.SaveChangesAsync();
    }

    private async Task<JsonElement> Get() =>
        await (await SignedInClient()).GetFromJsonAsync<JsonElement>(Statistics);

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
