using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;

namespace QuickPR.Infrastructure.Features.Reviews.ProcessReview;

internal class OllamaLlmProvider(
    [FromKeyedServices("Ollama")] HttpMessageHandler ollama,
    OllamaOptions options,
    ILogger<OllamaLlmProvider> logger) : ILlmProvider
{
    private const int ContextTokens = 8192;
    private const int MaxOutputTokens = 1500;
    private const string KeepAlive = "24h";
    private const string OutputLimitReached = "length";

    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(3);

    public async Task<string> CompleteJson(LlmRequest request, CancellationToken cancellationToken)
    {
        using var client = new HttpClient(ollama, disposeHandler: false)
        {
            BaseAddress = new Uri(options.BaseUrl),
            Timeout = Timeout
        };
        using var response = await client.PostAsJsonAsync("/api/chat", new
        {
            model = options.ReviewModel,
            stream = false,
            think = false,
            keep_alive = KeepAlive,
            format = JsonSerializer.Deserialize<JsonElement>(request.JsonSchema),
            options = new { temperature = 0.2, num_ctx = ContextTokens, num_predict = MaxOutputTokens },
            messages = new[]
            {
                new { role = "system", content = request.Instructions },
                new { role = "user", content = request.Input }
            }
        }, cancellationToken);
        response.EnsureSuccessStatusCode();

        var completion = (await response.Content.ReadFromJsonAsync<Completion>(cancellationToken))!;
        logger.LogInformation(
            "Ollama answered with {DoneReason} after {PromptTokens} prompt and {OutputTokens} output tokens",
            completion.DoneReason, completion.PromptTokens, completion.OutputTokens);

        if (completion.DoneReason == OutputLimitReached)
        {
            throw new TruncatedModelResponseException();
        }

        return completion.Message.Content;
    }

    private record Completion(
        [property: JsonPropertyName("message")] CompletionMessage Message,
        [property: JsonPropertyName("done_reason")] string? DoneReason,
        [property: JsonPropertyName("prompt_eval_count")] int? PromptTokens,
        [property: JsonPropertyName("eval_count")] int? OutputTokens);

    private record CompletionMessage([property: JsonPropertyName("content")] string Content);
}
