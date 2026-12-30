using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;

namespace QuickPR.Infrastructure.Features.Reviews.ProcessReview;

internal class OllamaEmbedder([FromKeyedServices("Ollama")] HttpMessageHandler ollama, OllamaOptions options)
{
    private const int Dimensions = 768;
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(1);

    public async Task<float[][]> Embed(IReadOnlyList<string> texts, CancellationToken cancellationToken)
    {
        using var client = new HttpClient(ollama, disposeHandler: false)
        {
            BaseAddress = new Uri(options.BaseUrl),
            Timeout = Timeout
        };
        using var response = await client.PostAsJsonAsync(
            "/api/embed", new { model = options.EmbedModel, input = texts }, cancellationToken);
        response.EnsureSuccessStatusCode();

        var embeddings = (await response.Content.ReadFromJsonAsync<Answer>(cancellationToken))?.Embeddings;
        return embeddings?.Length == texts.Count && embeddings.All(embedding => embedding.Length == Dimensions)
            ? embeddings
            : throw new HttpRequestException($"Ollama did not return one embedding of {Dimensions} numbers per text");
    }

    private record Answer([property: JsonPropertyName("embeddings")] float[][]? Embeddings);
}
