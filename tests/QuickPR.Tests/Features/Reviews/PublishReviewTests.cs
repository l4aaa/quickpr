using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using QuickPR.Application.Features.Reviews.ProcessReview;
using QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;
using QuickPR.Application.Features.Reviews.Shared;
using QuickPR.Domain.PullRequests;
using QuickPR.Domain.Repositories;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure;
using QuickPR.Infrastructure.Features.Reviews.ProcessReview;
using QuickPR.Infrastructure.GitHub;
using QuickPR.Infrastructure.Persistence;
using StackExchange.Redis;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class PublishReviewTests(ApiFixture api) : IAsyncLifetime
{
    private const string Head = "head-sha";
    private const string Patch = "@@ -0,0 +1,2 @@\n+def average(items):\n+    return total / len(items)";

    private readonly long _id = Random.Shared.NextInt64(1, long.MaxValue);
    private FakeGitHub _gitHub = null!;
    private readonly FakeModel _model = new();
    private IHost _host = null!;
    private Review _review = null!;

    public async Task InitializeAsync()
    {
        _gitHub = new FakeGitHub(_id);
        var builder = Host.CreateApplicationBuilder();
        builder.Services
            .AddSharedInfrastructure(api.ConnectionString)
            .AddGitHubApp(new GitHubAppOptions("1", "unused.pem"))
            .AddReviewAnalysis(new OllamaOptions("http://ollama.test", "test-model", "test-embed-model"))
            .AddPullRequestFetching()
            .AddReviewPublishing();
        builder.Services.AddKeyedSingleton<HttpMessageHandler>("GitHub", _gitHub);
        builder.Services.AddSingleton<ILlmProvider>(_model);
        _host = builder.Build();

        await _host.Services.GetRequiredService<IConnectionMultiplexer>().GetDatabase()
            .StringSetAsync($"github-installation-token:{_id}", FakeGitHub.Token, TimeSpan.FromHours(1));

        _review = new Review(Guid.CreateVersion7(), _id, Head);
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickPrDbContext>();
        db.Add(new Repository(_id, "owner/repo", _id));
        db.Add(new PullRequest(_id, _id, 7, "Title"));
        db.Add(_review);
        await db.SaveChangesAsync();
    }

    public Task DisposeAsync()
    {
        _host.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Posts_one_review_with_a_summary_and_inline_comments()
    {
        Assert.Null(await Run());

        var posted = Assert.Single(_gitHub.Posted);
        Assert.Equal((Head, "COMMENT"), (posted.GetProperty("commit_id").GetString(), posted.GetProperty("event").GetString()));
        Assert.StartsWith($"<!-- quickpr-review:{_review.Id} -->", posted.GetProperty("body").GetString());
        var comment = Assert.Single(posted.GetProperty("comments").EnumerateArray());
        Assert.Equal(("a.py", 2, "RIGHT"),
            (comment.GetProperty("path").GetString(), comment.GetProperty("line").GetInt32(), comment.GetProperty("side").GetString()));
        Assert.Equal(
            "**Bug, high severity**\n\nDivides by zero\n\n```suggestion\n    return total / max(len(items), 1)\n```",
            comment.GetProperty("body").GetString());
    }

    [Fact]
    public async Task Shows_a_check_that_is_in_progress_during_the_review_and_ends_neutral()
    {
        _model.OnCall = () => Assert.Equal("in_progress", Assert.Single(_gitHub.Checks).Status);

        await Run();

        var check = Assert.Single(_gitHub.Checks);
        Assert.Equal(1, _model.Calls);
        Assert.Equal(("QuickPR", Head, _review.Id.ToString()), (check.Name, check.HeadSha, check.ExternalId));
        Assert.Equal(("completed", "neutral", "QuickPR found 1 possible problem."),
            (check.Status, check.Conclusion, check.Title));
    }

    [Theory]
    [InlineData("draft", "Mark this pull request ready")]
    [InlineData("lines", "more than 800 lines")]
    [InlineData("closed", "was closed")]
    [InlineData("outdated", "newer commit")]
    public async Task The_check_of_a_skipped_review_explains_why(string kind, string explanation)
    {
        if (kind is "closed" or "outdated")
        {
            _gitHub.States.Enqueue(kind == "closed" ? ("closed", Head) : ("open", "newer-sha"));
        }
        else
        {
            GivenSkip(kind);
        }

        await Run();

        var check = Assert.Single(_gitHub.Checks);
        Assert.Equal(("completed", "neutral", "QuickPR did not review this commit"),
            (check.Status, check.Conclusion, check.Title));
        Assert.Contains(explanation, check.Summary);
    }

    [Fact]
    public async Task A_retried_review_continues_its_open_check()
    {
        _model.OnCall = () => throw new InvalidOperationException("transient");
        await Assert.ThrowsAsync<InvalidOperationException>(Run);
        Assert.Equal("in_progress", Assert.Single(_gitHub.Checks).Status);
        _model.OnCall = () => { };

        await Run();

        Assert.Equal("completed", Assert.Single(_gitHub.Checks).Status);
    }

    [Fact]
    public async Task Reviews_without_a_check_when_the_app_may_not_write_checks()
    {
        _gitHub.ForbidChecks = true;

        Assert.Null(await Run());

        Assert.Single(_gitHub.Posted);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "API rate limit exceeded", "x-ratelimit-reset", 1800, 1800)]
    [InlineData(HttpStatusCode.TooManyRequests, "API rate limit exceeded", "x-ratelimit-reset", 1800, 1800)]
    [InlineData(HttpStatusCode.Forbidden, "You have exceeded a secondary rate limit", "retry-after", 120, 120)]
    [InlineData(HttpStatusCode.Forbidden, "You have exceeded a secondary rate limit", null, 0, 60)]
    [InlineData(HttpStatusCode.TooManyRequests, "Too many requests", null, 0, 60)]
    public async Task A_rate_limit_stops_all_calls_until_it_is_over(
        HttpStatusCode status, string message, string? header, int seconds, int expectedWait)
    {
        _gitHub.Limit = () => Limited(status, message, header, seconds);
        await Assert.ThrowsAsync<GitHubRateLimitedException>(Run);
        var redis = _host.Services.GetRequiredService<IConnectionMultiplexer>().GetDatabase();
        var wait = await redis.KeyTimeToLiveAsync($"github-rate-limit:{_id}");
        Assert.InRange(wait!.Value.TotalSeconds, expectedWait - 10, expectedWait);

        _gitHub.Limit = null;
        var requests = _gitHub.Requests;
        await Assert.ThrowsAsync<GitHubRateLimitedException>(Run);
        Assert.Equal(requests, _gitHub.Requests);

        await redis.KeyDeleteAsync($"github-rate-limit:{_id}");
        Assert.Null(await Run());
        Assert.Single(_gitHub.Posted);
    }

    [Fact]
    public async Task A_rate_limit_after_posting_does_not_post_twice_and_still_completes_the_check()
    {
        _gitHub.OnPosted = () => _gitHub.Limit =
            () => Limited(HttpStatusCode.Forbidden, "You have exceeded a secondary rate limit", "retry-after", 60);
        await Assert.ThrowsAsync<GitHubRateLimitedException>(Run);
        Assert.Equal("in_progress", Assert.Single(_gitHub.Checks).Status);

        _gitHub.Limit = null;
        _gitHub.ExistingReviews.Add(Assert.Single(_gitHub.Posted).GetProperty("body").GetString()!);
        await _host.Services.GetRequiredService<IConnectionMultiplexer>().GetDatabase()
            .KeyDeleteAsync($"github-rate-limit:{_id}");
        await Run();

        Assert.Single(_gitHub.Posted);
        Assert.Equal("completed", Assert.Single(_gitHub.Checks).Status);
    }

    private static HttpResponseMessage Limited(HttpStatusCode status, string message, string? header, int seconds)
    {
        var response = new HttpResponseMessage(status)
        {
            Content = new StringContent(JsonSerializer.Serialize(new { message }), Encoding.UTF8, "application/json")
        };
        if (header == "x-ratelimit-reset")
        {
            response.Headers.Add("x-ratelimit-remaining", "0");
            response.Headers.Add(header, DateTimeOffset.UtcNow.AddSeconds(seconds).ToUnixTimeSeconds().ToString());
        }
        else if (header is not null)
        {
            response.Headers.Add(header, seconds.ToString());
        }

        return response;
    }

    [Theory]
    [InlineData(null, "medium", 1)]
    [InlineData(Strictness.Relaxed, "medium", 0)]
    [InlineData(Strictness.Relaxed, "high", 1)]
    [InlineData(Strictness.Normal, "low", 0)]
    [InlineData(Strictness.Strict, "low", 1)]
    public async Task Posts_only_findings_the_repository_strictness_allows(
        Strictness? strictness, string severity, int expectedComments)
    {
        if (strictness is { } saved)
        {
            await GivenSettings(saved, "Check the math.");
        }

        _model.Severity = severity;

        await Run();

        Assert.Equal(expectedComments, Assert.Single(_gitHub.Posted).GetProperty("comments").GetArrayLength());
        Assert.Equal(strictness is not null, _model.LastInput!.StartsWith("<repository-notes>\nCheck the math.\n"));
    }

    [Fact]
    public async Task Does_not_review_again_once_the_marker_is_posted()
    {
        _gitHub.ExistingReviews.Add($"Earlier\n<!-- quickpr-review:{_review.Id} -->");

        Assert.Null(await Run());

        Assert.Empty(_gitHub.Posted);
        Assert.Equal(0, _model.Calls);
    }

    [Theory]
    [InlineData(ReviewStatus.Completed, 0)]
    [InlineData(ReviewStatus.Failed, 1)]
    public async Task Leaves_out_a_finding_already_posted_on_an_unchanged_line(ReviewStatus earlier, int expectedComments)
    {
        await GivenEarlierReview(earlier, new Finding(Guid.CreateVersion7(), Guid.Empty, "a.py", 9,
            "return total / len(items)", FindingCategory.Bug, Severity.Low, "Other words", null));

        await Run();

        var posted = Assert.Single(_gitHub.Posted);
        Assert.Equal(expectedComments, posted.GetProperty("comments").GetArrayLength());
        Assert.Equal(expectedComments == 0,
            posted.GetProperty("body").GetString()!.Contains("1 finding was left out"));
    }

    [Fact]
    public async Task Skips_when_a_new_commit_arrives_before_posting()
    {
        _gitHub.States.Enqueue(("open", Head));
        _gitHub.States.Enqueue(("open", Head));
        _gitHub.States.Enqueue(("open", "newer-sha"));

        Assert.Equal(SkipReason.Outdated, await Run());

        Assert.Equal(1, _model.Calls);
        Assert.Empty(_gitHub.Posted);
    }

    [Fact]
    public async Task Posts_one_review_without_inline_comments_when_GitHub_rejects_them()
    {
        _gitHub.RejectComments = true;

        Assert.Null(await Run());

        Assert.Equal(2, _gitHub.Attempts);
        var posted = Assert.Single(_gitHub.Posted);
        Assert.Equal(0, posted.GetProperty("comments").GetArrayLength());
        Assert.Contains("- a\\.py, line 2: **Bug, high severity** Divides by zero",
            posted.GetProperty("body").GetString());
    }

    [Theory]
    [InlineData("draft", SkipReason.Draft, "draft")]
    [InlineData("bot", SkipReason.ByBot, "opened by bots")]
    [InlineData("files", SkipReason.TooManyFiles, "more than 20 files")]
    [InlineData("lines", SkipReason.TooManyLines, "more than 800 lines")]
    public async Task Explains_a_skipped_pull_request_with_one_comment(string kind, SkipReason expected, string explanation)
    {
        GivenSkip(kind);

        Assert.Equal(expected, await Run());
        Assert.Equal(expected, await Run());

        var comment = Assert.Single(_gitHub.Comments);
        Assert.StartsWith($"<!-- quickpr-skip:{expected} -->\n", comment);
        Assert.Contains(explanation, comment);
        Assert.Empty(_gitHub.Posted);
        Assert.Equal(0, _model.Calls);
    }

    [Fact]
    public async Task Each_skip_reason_is_explained_once_per_pull_request()
    {
        GivenSkip("draft");
        await Run();
        _gitHub.Draft = false;
        GivenSkip("lines");

        await Run();
        await Run();

        Assert.Equal(2, _gitHub.Comments.Count);
    }

    [Theory]
    [InlineData("closed", Head, SkipReason.Closed)]
    [InlineData("open", "newer-sha", SkipReason.Outdated)]
    public async Task Does_not_comment_on_a_closed_or_outdated_pull_request(string state, string sha, SkipReason expected)
    {
        _gitHub.Draft = true;
        _gitHub.States.Enqueue((state, sha));

        Assert.Equal(expected, await Run());

        Assert.Empty(_gitHub.Comments);
    }

    [Fact]
    public async Task Does_not_comment_when_there_is_nothing_to_review()
    {
        _gitHub.Files = [new { filename = "image.png", status = "added", changes = 0, patch = (string?)null }];

        Assert.Equal(SkipReason.NothingToReview, await Run());

        Assert.Empty(_gitHub.Comments);
    }

    private void GivenSkip(string kind)
    {
        switch (kind)
        {
            case "draft":
                _gitHub.Draft = true;
                break;
            case "bot":
                _gitHub.Author = "Bot";
                break;
            case "files":
                _gitHub.Files = [.. Enumerable.Range(1, 21).Select(n => new { filename = $"{n}.py", status = "added", changes = 1, patch = (string?)"@@" })];
                break;
            default:
                _gitHub.Files = [new { filename = "a.py", status = "added", changes = 801, patch = (string?)Patch }];
                break;
        }
    }

    private async Task<SkipReason?> Run()
    {
        await using var scope = _host.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IReviewPipeline>().Run(_review, CancellationToken.None);
    }

    [Fact]
    public async Task Skips_without_calling_the_model_when_the_repository_ignores_every_changed_file()
    {
        await GivenSettings(Strictness.Strict, "", ["**/*.py"]);

        Assert.Equal(SkipReason.NothingToReview, await Run());

        Assert.Equal(0, _model.Calls);
        Assert.Empty(_gitHub.Posted);
        Assert.Empty(_gitHub.Comments);
    }

    private async Task GivenSettings(Strictness strictness, string instructions, string[]? ignoredPaths = null)
    {
        var settings = new RepositorySettings(_id);
        Assert.True(settings.Update(strictness, ignoredPaths ?? [], instructions));
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickPrDbContext>();
        db.Add(settings);
        await db.SaveChangesAsync();
    }

    private async Task GivenEarlierReview(ReviewStatus status, Finding finding)
    {
        var earlier = new Review(Guid.CreateVersion7(), _id, "earlier-sha");
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickPrDbContext>();
        db.Add(earlier);
        db.Entry(earlier).Property(review => review.Status).CurrentValue = status;
        db.Add(finding);
        db.Entry(finding).Property(f => f.ReviewId).CurrentValue = earlier.Id;
        await db.SaveChangesAsync();
    }

    private sealed class FakeModel : ILlmProvider
    {
        private int _calls;

        public int Calls => _calls;

        public string Severity { get; set; } = "high";

        public Action OnCall { get; set; } = () => { };

        public string? LastInput { get; private set; }

        public Task<string> CompleteJson(LlmRequest request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            LastInput = request.Input;
            OnCall();
            return Task.FromResult($$"""
                {"findings":[{"line":2,"quote":"return total / len(items)","category":"bug","severity":"{{Severity}}",
                "message":"Divides by zero","suggestion":"return total / max(len(items), 1)"}]}
                """);
        }
    }

    private sealed class FakeGitHub(long repositoryId) : HttpMessageHandler
    {
        public const string Token = "installation-token";
        private const string PullRequest = "https://api.github.com/repos/owner/repo/pulls/7";
        private const string IssueComments = "https://api.github.com/repos/owner/repo/issues/7/comments";

        public Queue<(string State, string Sha)> States { get; } = new();

        public List<string> ExistingReviews { get; } = [];

        public List<string> Comments { get; } = [];

        public bool Draft { get; set; }

        public string Author { get; set; } = "User";

        public List<object> Files { get; set; } =
            [new { filename = "a.py", status = "added", changes = 2, patch = (string?)Patch }];

        public List<JsonElement> Posted { get; } = [];

        public bool RejectComments { get; set; }

        public int Attempts { get; private set; }

        public List<Check> Checks { get; } = [];

        public bool ForbidChecks { get; set; }

        public Func<HttpResponseMessage>? Limit { get; set; }

        public Action OnPosted { get; set; } = () => { };

        public int Requests { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            if (Limit is not null)
            {
                return Limit();
            }

            if (request.Headers.Authorization?.Parameter != Token)
            {
                return Respond(HttpStatusCode.Unauthorized, new { message = "Bad credentials" });
            }

            var path = request.RequestUri!.GetLeftPart(UriPartial.Path);
            if (request.Method == HttpMethod.Get && path == PullRequest)
            {
                var (state, sha) = States.TryDequeue(out var next) ? next : ("open", Head);
                return Respond(HttpStatusCode.OK,
                    new { number = 7, state, draft = Draft, user = new { login = "author", type = Author }, head = new { sha } });
            }

            if (request.Method == HttpMethod.Get && path == $"{PullRequest}/files")
            {
                return Respond(HttpStatusCode.OK, Files);
            }

            if (request.Method == HttpMethod.Get && path == IssueComments)
            {
                return Respond(HttpStatusCode.OK, Comments.Select((body, index) => new { id = index + 1, body }));
            }

            if (request.Method == HttpMethod.Post && path == IssueComments)
            {
                using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
                Comments.Add(json.RootElement.GetProperty("body").GetString()!);
                return Respond(HttpStatusCode.Created, new { id = Comments.Count });
            }

            if (request.Method == HttpMethod.Get && path == $"{PullRequest}/reviews")
            {
                return Respond(HttpStatusCode.OK, ExistingReviews.Select((body, index) => new { id = index + 1, body }));
            }

            if (request.Method == HttpMethod.Post && path == $"{PullRequest}/reviews")
            {
                Attempts++;
                var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement.Clone();
                if (RejectComments && body.GetProperty("comments").GetArrayLength() > 0)
                {
                    return Respond(HttpStatusCode.UnprocessableEntity, new { message = "Unprocessable Entity" });
                }

                Posted.Add(body);
                OnPosted();
                return Respond(HttpStatusCode.OK, new { id = 99 });
            }

            var repository = $"https://api.github.com/repositories/{repositoryId}";
            var isCheckCall = request.Method.Method switch
            {
                "GET" => path == $"{repository}/commits/{Head}/check-runs",
                "POST" => path == $"{repository}/check-runs",
                "PATCH" => path.StartsWith($"{repository}/check-runs/", StringComparison.Ordinal),
                _ => false
            };
            return isCheckCall
                ? await RespondToChecks(request, path, cancellationToken)
                : Respond(HttpStatusCode.NotFound, new { message = "Not Found" });
        }

        private async Task<HttpResponseMessage> RespondToChecks(
            HttpRequestMessage request, string path, CancellationToken cancellationToken)
        {
            if (ForbidChecks)
            {
                return Respond(HttpStatusCode.Forbidden, new { message = "Resource not accessible by integration" });
            }

            if (request.Method == HttpMethod.Get)
            {
                return Respond(HttpStatusCode.OK, new
                {
                    total_count = Checks.Count,
                    check_runs = Checks.Select((check, index) => new
                    {
                        id = index + 1, external_id = check.ExternalId, status = check.Status
                    })
                });
            }

            using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            var body = json.RootElement;
            if (request.Method == HttpMethod.Post)
            {
                Checks.Add(new Check(body.GetProperty("name").GetString(), body.GetProperty("head_sha").GetString(),
                    body.GetProperty("external_id").GetString(), body.GetProperty("status").GetString()));
                return Respond(HttpStatusCode.Created, new { id = Checks.Count });
            }

            var index = int.Parse(path.Split('/')[^1]) - 1;
            Checks[index] = Checks[index] with
            {
                Status = body.GetProperty("status").GetString(),
                Conclusion = body.GetProperty("conclusion").GetString(),
                Title = body.GetProperty("output").GetProperty("title").GetString(),
                Summary = body.GetProperty("output").GetProperty("summary").GetString()
            };
            return Respond(HttpStatusCode.OK, new { id = index + 1 });
        }

        public record Check(
            string? Name, string? HeadSha, string? ExternalId, string? Status,
            string? Conclusion = null, string? Title = null, string? Summary = null);

        private static HttpResponseMessage Respond(HttpStatusCode status, object body) =>
            new(status) { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };
    }
}
