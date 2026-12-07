using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using QuickPR.Application.Features.Reviews.ProcessReview.Fetching;
using QuickPR.Domain.PullRequests;
using QuickPR.Domain.Repositories;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure;
using QuickPR.Infrastructure.Features.Reviews.ProcessReview;
using QuickPR.Infrastructure.GitHub;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class FetchPullRequestTests(ApiFixture api) : IAsyncLifetime
{
    private const string AppId = "12345";
    private const string Head = "head-sha";

    private readonly long _id = Random.Shared.NextInt64(1, long.MaxValue);
    private readonly RSA _key = RSA.Create(2048);
    private readonly string _keyPath = Path.GetTempFileName();
    private FakeGitHubApp _gitHub = null!;
    private IHost _host = null!;
    private Review _review = null!;
    private string[] _ignored = [];

    public async Task InitializeAsync()
    {
        await File.WriteAllTextAsync(_keyPath, _key.ExportRSAPrivateKeyPem());
        _gitHub = new FakeGitHubApp(_id, _key);

        var builder = Host.CreateApplicationBuilder();
        builder.Services
            .AddSharedInfrastructure(api.ConnectionString)
            .AddGitHubApp(new GitHubAppOptions(AppId, _keyPath))
            .AddPullRequestFetching();
        builder.Services.AddKeyedSingleton<HttpMessageHandler>("GitHub", _gitHub);
        _host = builder.Build();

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
        _key.Dispose();
        File.Delete(_keyPath);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Returns_the_patches_that_can_be_reviewed()
    {
        _gitHub.Files =
        [
            ChangedFileJson("src/a.cs", changes: 2, patch: "@@ a"),
            ChangedFileJson("deleted.cs", changes: 3, patch: "@@ deleted", status: "removed"),
            ChangedFileJson("image.png", changes: 0, patch: null)
        ];

        var result = await Fetch();

        Assert.Null(result.SkipReason);
        Assert.Equal([new ReviewableFile("src/a.cs", "@@ a")], result.Files);
    }

    [Fact]
    public async Task Signs_in_as_the_app_once_and_reuses_the_installation_token()
    {
        _gitHub.Files = [ChangedFileJson("a.cs", changes: 1, patch: "@@")];

        await Fetch();
        await Fetch();

        Assert.Equal(1, _gitHub.TokensIssued);
        var claims = _gitHub.AppClaims!.Value;
        Assert.Equal(AppId, claims.GetProperty("iss").GetString());
        var lifetime = claims.GetProperty("exp").GetInt64() - claims.GetProperty("iat").GetInt64();
        Assert.InRange(lifetime, 1, 600);
        Assert.True(claims.GetProperty("iat").GetInt64() < DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    }

    [Fact]
    public async Task A_rejected_installation_token_is_replaced_on_the_next_attempt()
    {
        _gitHub.Files = [ChangedFileJson("a.cs", changes: 1, patch: "@@")];
        await Fetch();
        _gitHub.RevokeTokens();

        await Assert.ThrowsAsync<Octokit.AuthorizationException>(Fetch);
        var result = await Fetch();

        Assert.Null(result.SkipReason);
        Assert.Equal(2, _gitHub.TokensIssued);
    }

    [Theory]
    [InlineData("closed", Head, SkipReason.Closed)]
    [InlineData("open", "newer-sha", SkipReason.Outdated)]
    public async Task Skips_a_closed_or_outdated_pull_request_without_listing_files(
        string state, string sha, SkipReason expected)
    {
        _gitHub.States.Enqueue((state, sha));

        var result = await Fetch();

        Assert.Equal(expected, result.SkipReason);
        Assert.Equal(0, _gitHub.FilePages);
    }

    [Theory]
    [InlineData(true, "User", SkipReason.Draft)]
    [InlineData(false, "Bot", SkipReason.ByBot)]
    public async Task Skips_a_draft_or_bot_pull_request_without_listing_files(
        bool draft, string author, SkipReason expected)
    {
        (_gitHub.Draft, _gitHub.Author) = (draft, author);

        var result = await Fetch();

        Assert.Equal(expected, result.SkipReason);
        Assert.Equal(0, _gitHub.FilePages);
    }

    [Fact]
    public async Task A_closed_draft_is_skipped_as_closed()
    {
        _gitHub.Draft = true;
        _gitHub.States.Enqueue(("closed", Head));

        Assert.Equal(SkipReason.Closed, (await Fetch()).SkipReason);
    }

    [Fact]
    public async Task Skips_when_a_new_commit_arrives_while_files_are_listed()
    {
        _gitHub.Files = [ChangedFileJson("a.cs", changes: 1, patch: "@@")];
        _gitHub.States.Enqueue(("open", Head));
        _gitHub.States.Enqueue(("open", "newer-sha"));

        var result = await Fetch();

        Assert.Equal(SkipReason.Outdated, result.SkipReason);
        Assert.Empty(result.Files);
    }

    [Theory]
    [InlineData(20, 40, null)]
    [InlineData(21, 1, SkipReason.TooManyFiles)]
    [InlineData(1, 800, null)]
    [InlineData(1, 801, SkipReason.TooManyLines)]
    [InlineData(150, 1, SkipReason.TooManyFiles)]
    public async Task Applies_the_size_limits(int files, int linesPerFile, SkipReason? expected)
    {
        _gitHub.Files = [.. Enumerable.Range(1, files).Select(n => ChangedFileJson($"{n}.cs", linesPerFile, "@@"))];

        var result = await Fetch();

        Assert.Equal(expected, result.SkipReason);
        Assert.Equal(1, _gitHub.FilePages);
    }

    [Fact]
    public async Task Removed_files_do_not_count_toward_the_line_limit()
    {
        _gitHub.Files =
        [
            ChangedFileJson("old.cs", changes: 1000, patch: "@@", status: "removed"),
            ChangedFileJson("a.cs", changes: 20, patch: "@@")
        ];

        var result = await Fetch();

        Assert.Null(result.SkipReason);
        Assert.Equal([new ReviewableFile("a.cs", "@@")], result.Files);
    }

    [Fact]
    public async Task A_large_file_without_a_patch_still_counts_toward_the_line_limit()
    {
        _gitHub.Files = [ChangedFileJson("huge.json", changes: 5000, patch: null), ChangedFileJson("a.cs", changes: 1, patch: "@@")];

        Assert.Equal(SkipReason.TooManyLines, (await Fetch()).SkipReason);
    }

    [Fact]
    public async Task Cancelling_stops_the_GitHub_request_in_flight()
    {
        _gitHub.HoldFiles = true;
        using var cancel = new CancellationTokenSource();

        var fetching = Fetch(cancel.Token);
        await _gitHub.FilesRequested.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await cancel.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fetching);
        await _gitHub.FilesCancelled.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Skips_when_there_is_nothing_to_review()
    {
        _gitHub.Files = [ChangedFileJson("image.png", changes: 0, patch: null)];

        Assert.Equal(SkipReason.NothingToReview, (await Fetch()).SkipReason);
    }

    [Fact]
    public async Task Ignored_files_are_not_reviewed_and_do_not_count_toward_the_limits()
    {
        _ignored = ["vendor/**", "**/*.lock"];
        _gitHub.Files =
        [
            .. Enumerable.Range(1, 30).Select(n => ChangedFileJson($"vendor/lib/{n}.js", changes: 1, patch: "@@")),
            ChangedFileJson("web/package.lock", changes: 5000, patch: "@@"),
            ChangedFileJson("src/a.cs", changes: 2, patch: "@@ a")
        ];

        var result = await Fetch();

        Assert.Null(result.SkipReason);
        Assert.Equal([new ReviewableFile("src/a.cs", "@@ a")], result.Files);
        Assert.Contains("per_page=100", _gitHub.FilesQuery);
        Assert.Equal(1, _gitHub.FilePages);
    }

    [Theory]
    [InlineData("*.md", "docs/a.md", false)]
    [InlineData("**/*.md", "docs/a.md", true)]
    [InlineData("docs/*", "docs/a.md", true)]
    [InlineData("docs/*", "docs/deep/a.md", false)]
    [InlineData("Docs/**", "docs/a.md", false)]
    public async Task Matches_globs_by_folder_and_case(string pattern, string path, bool ignored)
    {
        _ignored = [pattern];
        _gitHub.Files = [ChangedFileJson(path, changes: 1, patch: "@@"), ChangedFileJson("src/a.cs", changes: 1, patch: "@@")];

        var result = await Fetch();

        Assert.Equal(!ignored, result.Files.Any(file => file.Path == path));
    }

    [Fact]
    public async Task Skips_when_every_changed_file_is_ignored()
    {
        _ignored = ["**/*.lock"];
        _gitHub.Files = [ChangedFileJson("package.lock", changes: 10, patch: "@@")];

        Assert.Equal(SkipReason.NothingToReview, (await Fetch()).SkipReason);
    }

    [Fact]
    public async Task A_full_page_of_files_is_too_many_even_when_most_are_ignored()
    {
        _ignored = ["vendor/**"];
        _gitHub.Files =
        [
            .. Enumerable.Range(1, 99).Select(n => ChangedFileJson($"vendor/{n}.js", changes: 1, patch: "@@")),
            ChangedFileJson("src/a.cs", changes: 1, patch: "@@")
        ];

        Assert.Equal(SkipReason.TooManyFiles, (await Fetch()).SkipReason);
    }

    private async Task<FetchResult> Fetch() => await Fetch(CancellationToken.None);

    private async Task<FetchResult> Fetch(CancellationToken cancellationToken)
    {
        await using var scope = _host.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<PullRequestFetcher>()
            .Fetch(_review, _ignored, cancellationToken);
    }

    private static object ChangedFileJson(string filename, int changes, string? patch, string status = "modified") =>
        new { filename, status, changes, patch };

    private sealed class FakeGitHubApp(long installationId, RSA key) : HttpMessageHandler
    {
        private const string Api = "https://api.github.com";

        private string? _validToken;

        public List<object> Files { get; set; } = [];

        public Queue<(string State, string Sha)> States { get; } = new();

        public bool Draft { get; set; }

        public string Author { get; set; } = "User";

        public int TokensIssued { get; private set; }

        public int FilePages { get; private set; }

        public string? FilesQuery { get; private set; }

        public bool HoldFiles { get; set; }

        public TaskCompletionSource FilesRequested { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource FilesCancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public JsonElement? AppClaims { get; private set; }

        public void RevokeTokens() => _validToken = null;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.GetLeftPart(UriPartial.Path);
            var credential = request.Headers.Authorization?.ToString().Split(' ').Last();

            if (path == $"{Api}/app/installations/{installationId}/access_tokens")
            {
                if (!IsSignedByApp(credential!))
                {
                    return Respond(HttpStatusCode.Unauthorized, new { message = "Bad credentials" });
                }

                _validToken = $"installation-token-{++TokensIssued}";
                return Respond(HttpStatusCode.Created,
                    new { token = _validToken, expires_at = DateTimeOffset.UtcNow.AddHours(1) });
            }

            if (_validToken is null || credential != _validToken)
            {
                return Respond(HttpStatusCode.Unauthorized, new { message = "Bad credentials" });
            }

            if (path == $"{Api}/repos/owner/repo/pulls/7")
            {
                var (state, sha) = States.TryDequeue(out var next) ? next : ("open", Head);
                return Respond(HttpStatusCode.OK,
                    new { number = 7, state, draft = Draft, user = new { login = "author", type = Author }, head = new { sha } });
            }

            if (path == $"{Api}/repos/owner/repo/pulls/7/files")
            {
                if (HoldFiles)
                {
                    return Hold(cancellationToken);
                }

                FilePages++;
                FilesQuery = request.RequestUri.Query;
                var page = request.RequestUri.Query.Split('&', '?')
                    .Where(part => part.StartsWith("page=")).Select(part => int.Parse(part[5..])).SingleOrDefault(1);
                var response = Respond(HttpStatusCode.OK, Files.Skip((page - 1) * 100).Take(100));
                if (page * 100 < Files.Count)
                {
                    response.Result.Headers.Add("Link", $"<{path}?per_page=100&page={page + 1}>; rel=\"next\"");
                }

                return response;
            }

            return Respond(HttpStatusCode.NotFound, new { message = "Not Found" });
        }

        private async Task<HttpResponseMessage> Hold(CancellationToken cancellationToken)
        {
            FilesRequested.TrySetResult();
            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            finally
            {
                FilesCancelled.TrySetResult();
            }

            throw new InvalidOperationException("The held request was released without cancellation");
        }

        private bool IsSignedByApp(string jwt)
        {
            var parts = jwt.Split('.');
            if (parts.Length != 3 || !key.VerifyData(
                    Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"), Base64Url.DecodeFromChars(parts[2]),
                    HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
            {
                return false;
            }

            AppClaims = JsonDocument.Parse(Base64Url.DecodeFromChars(parts[1])).RootElement.Clone();
            return true;
        }

        private static Task<HttpResponseMessage> Respond(HttpStatusCode status, object body) =>
            Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
            });
    }
}
