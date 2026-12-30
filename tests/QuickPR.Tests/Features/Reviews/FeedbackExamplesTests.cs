using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;
using QuickPR.Domain.PullRequests;
using QuickPR.Domain.Repositories;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure;
using QuickPR.Infrastructure.Features.Reviews.ProcessReview;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class FeedbackExamplesTests(ApiFixture api)
{
    private readonly string _topic = $"topic-{Guid.NewGuid():N}";
    private readonly FakeEmbedder _embedder = new();

    [Fact]
    public async Task Finds_the_nearest_feedback_of_any_repository_with_its_majority_vote()
    {
        _embedder.Angles[$"{_topic}-far"] = 80;
        _embedder.Angles[$"{_topic}-first"] = 5;
        _embedder.Angles[$"{_topic}-second"] = 10;
        _embedder.Angles[$"{_topic}-tied"] = 1;
        await GivenFinding($"{_topic}-second", (1, true, null));
        await GivenFinding($"{_topic}-far", (1, true, null));
        await GivenFinding($"{_topic}-tied", (1, true, null), (2, false, null));
        await GivenFinding($"{_topic}-first", (1, true, "Outvoted"), (2, false, null), (3, false, "Checked above"));

        var examples = Assert.Single(await SimilarTo(_topic));

        Assert.Equal(
            [
                new FeedbackExample($"{_topic}-first", "Message", Helpful: false, "Checked above"),
                new FeedbackExample($"{_topic}-second", "Message", Helpful: true, Reason: null)
            ],
            examples);
    }

    [Fact]
    public async Task Returns_a_limited_number_of_examples_and_embeds_each_finding_once()
    {
        for (var n = 0; n <= FeedbackExamples.MaxExamples; n++)
        {
            await GivenFinding($"{_topic}-{n}", (1, true, null));
        }

        Assert.Equal(FeedbackExamples.MaxExamples, Assert.Single(await SimilarTo(_topic)).Count);
        _embedder.Texts.Clear();
        var again = await SimilarTo(_topic, _topic);

        Assert.Equal(2, again.Count);
        Assert.Equal(2, _embedder.Texts.Count);
        Assert.All(_embedder.Texts, text => Assert.StartsWith("search_query: ", text));
    }

    [Fact]
    public async Task Reviews_without_examples_when_embedding_fails()
    {
        await GivenFinding(_topic, (1, true, null));
        _embedder.Status = HttpStatusCode.NotFound;

        Assert.Empty(Assert.Single(await SimilarTo(_topic)));
    }

    [Fact]
    public async Task Reviews_without_examples_when_the_model_has_another_vector_size()
    {
        await GivenFinding(_topic, (1, true, null));
        _embedder.Dimensions = 384;

        Assert.Empty(Assert.Single(await SimilarTo(_topic)));
    }

    private async Task<IReadOnlyList<IReadOnlyList<FeedbackExample>>> SimilarTo(params string[] addedLines)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Services
            .AddSharedInfrastructure(api.ConnectionString)
            .AddReviewAnalysis(new OllamaOptions("http://ollama.test:11434", "test-model", "test-embed-model"));
        builder.Services.AddKeyedSingleton<HttpMessageHandler>("Ollama", _embedder);
        using var host = builder.Build();
        await using var scope = host.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IFeedbackExamples>().SimilarTo(
            [.. addedLines.Select(line => new DiffChunk("a.py", line, new Dictionary<int, string> { [1] = line }))],
            CancellationToken.None);
    }

    private async Task GivenFinding(string lineText, params (long UserId, bool Helpful, string? Reason)[] votes)
    {
        var id = Random.Shared.NextInt64(1, long.MaxValue);
        var review = new Review(Guid.CreateVersion7(), id, "head");
        var finding = new Finding(Guid.CreateVersion7(), review.Id, "a.py", 1, lineText,
            FindingCategory.Bug, Severity.High, "Message", null);

        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickPrDbContext>();
        db.AddRange(new Repository(id, "owner/repo", 1), new PullRequest(id, id, 1, "Title"), review, finding);
        db.AddRange(votes.Select(vote => new FindingFeedback(finding.Id, vote.UserId, vote.Helpful, vote.Reason)));
        await db.SaveChangesAsync();
    }

    private sealed class FakeEmbedder : HttpMessageHandler
    {
        public int Dimensions { get; set; } = 768;

        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        public Dictionary<string, double> Angles { get; } = [];

        public List<string> Texts { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("http://ollama.test:11434/api/embed", request.RequestUri!.AbsoluteUri);
            var body = await request.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken);
            Assert.Equal("test-embed-model", body.GetProperty("model").GetString());
            string[] texts = [.. body.GetProperty("input").EnumerateArray().Select(text => text.GetString()!)];
            Texts.AddRange(texts);

            return new HttpResponseMessage(Status)
            {
                Content = JsonContent.Create(new { embeddings = texts.Select(Embed) })
            };
        }

        private float[] Embed(string text)
        {
            var vector = new float[Dimensions];
            var topic = text.IndexOf("topic-", StringComparison.Ordinal);
            if (topic < 0)
            {
                vector[^1] = 1;
                return vector;
            }

            var axis = Convert.ToInt32(text.Substring(topic + 6, 4), 16) % (Dimensions / 2 - 1) * 2;
            var angle = Angles.FirstOrDefault(entry => text.Contains(entry.Key)).Value * Math.PI / 180;
            vector[axis] = (float)Math.Cos(angle);
            vector[axis + 1] = (float)Math.Sin(angle);
            return vector;
        }
    }
}
