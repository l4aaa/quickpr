using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;
using QuickPR.Application.Features.Reviews.ProcessReview.Fetching;
using QuickPR.Domain.PullRequests;
using QuickPR.Domain.Repositories;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure;
using QuickPR.Infrastructure.Features.Reviews.ProcessReview;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class AnalysisInfrastructureTests(ApiFixture api)
{
    private readonly FakeOllama _ollama = new();

    [Fact]
    public async Task Analyzes_through_Ollama_and_replaces_the_saved_findings()
    {
        var review = await GivenReview();
        using var host = CreateHost();
        ReviewableFile[] files = [new("a.py", "@@ -0,0 +1 @@\n+x = 1 / 0")];

        _ollama.Content = Finding("first");
        await Analyze(host, review, files);
        _ollama.Content = Finding("second");
        await Analyze(host, review, files);

        await using var scope = api.Services.CreateAsyncScope();
        var saved = await scope.ServiceProvider.GetRequiredService<QuickPrDbContext>()
            .Findings.Where(finding => finding.ReviewId == review.Id).ToListAsync();
        var finding = Assert.Single(saved);
        Assert.Equal(("second", Severity.High, FindingCategory.Bug, 1), (finding.Message, finding.Severity, finding.Category, finding.Line));
    }

    [Fact]
    public async Task Asks_Ollama_for_bounded_structured_output()
    {
        using var host = CreateHost();

        await Analyze(host, await GivenReview(), [new("a.py", "@@ -0,0 +1 @@\n+x")]);

        Assert.Equal("http://ollama.test:11434/api/chat", _ollama.Url);
        var request = _ollama.Request!.Value;
        Assert.Equal("test-model", request.GetProperty("model").GetString());
        Assert.False(request.GetProperty("stream").GetBoolean());
        Assert.False(request.GetProperty("think").GetBoolean());
        Assert.Equal("24h", request.GetProperty("keep_alive").GetString());
        Assert.Equal("object", request.GetProperty("format").GetProperty("type").GetString());
        Assert.Equal(8192, request.GetProperty("options").GetProperty("num_ctx").GetInt32());
        Assert.Equal(1500, request.GetProperty("options").GetProperty("num_predict").GetInt32());
        Assert.Equal(["system", "user"],
            request.GetProperty("messages").EnumerateArray().Select(m => m.GetProperty("role").GetString()));
    }

    [Fact]
    public async Task An_Ollama_error_on_every_chunk_fails_the_attempt()
    {
        _ollama.Status = HttpStatusCode.InternalServerError;
        using var host = CreateHost();
        var review = await GivenReview();

        await Assert.ThrowsAsync<InvalidModelResponseException>(
            () => Analyze(host, review, [new("a.py", "@@ -0,0 +1 @@\n+x")]));
    }

    [Fact]
    public async Task An_answer_cut_off_at_the_output_limit_is_not_used()
    {
        _ollama.Content = Finding("cut off");
        _ollama.DoneReason = "length";
        using var host = CreateHost();
        var review = await GivenReview();

        await Assert.ThrowsAsync<InvalidModelResponseException>(
            () => Analyze(host, review, [new("a.py", "@@ -0,0 +1 @@\n+x = 1 / 0")]));
    }

    private IHost CreateHost()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Services
            .AddSharedInfrastructure(api.ConnectionString)
            .AddReviewAnalysis(new OllamaOptions("http://ollama.test:11434", "test-model", "test-embed-model"));
        builder.Services.AddKeyedSingleton<HttpMessageHandler>("Ollama", _ollama);

        return builder.Build();
    }

    private static async Task Analyze(IHost host, Review review, ReviewableFile[] files)
    {
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ReviewAnalyzer>().Analyze(review, files, new RepositorySettings(1), CancellationToken.None);
    }

    private async Task<Review> GivenReview()
    {
        var id = Random.Shared.NextInt64(1, long.MaxValue);
        var review = new Review(Guid.CreateVersion7(), id, "head");

        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickPrDbContext>();
        db.Add(new Repository(id, "owner/repo", 1));
        db.Add(new PullRequest(id, id, 1, "Title"));
        db.Add(review);
        await db.SaveChangesAsync();

        return review;
    }

    private static string Finding(string message) => JsonSerializer.Serialize(new
    {
        findings = new[] { new { line = 1, quote = "x = 1 / 0", category = "bug", severity = "high", message } }
    });

    private sealed class FakeOllama : HttpMessageHandler
    {
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        public string Content { get; set; } = """{"findings":[]}""";

        public string DoneReason { get; set; } = "stop";

        public string? Url { get; private set; }

        public JsonElement? Request { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Url = request.RequestUri!.AbsoluteUri;
            Request = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement.Clone();

            return new HttpResponseMessage(Status)
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(new { message = new { role = "assistant", content = Content }, done = true, done_reason = DoneReason, prompt_eval_count = 100, eval_count = 20 }),
                    Encoding.UTF8, "application/json")
            };
        }
    }
}
