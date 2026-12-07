using System.Text.Json;
using System.Text.Json.Serialization;
using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;

public static class ModelResponse
{
    public const int MaxFindingsPerChunk = 5;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    public static string Schema { get; } = JsonSerializer.Serialize(new
    {
        type = "object",
        properties = new
        {
            findings = new
            {
                type = "array",
                maxItems = MaxFindingsPerChunk,
                items = new
                {
                    type = "object",
                    properties = new
                    {
                        line = new { type = "integer" },
                        quote = new { type = "string" },
                        category = new { type = "string", @enum = Names<FindingCategory>() },
                        severity = new { type = "string", @enum = Names<Severity>() },
                        message = new { type = "string" },
                        suggestion = new { type = "string" }
                    },
                    required = new[] { "line", "quote", "category", "severity", "message" }
                }
            }
        },
        required = new[] { "findings" }
    });

    public static ParsedResponse? Parse(string response)
    {
        try
        {
            using var document = JsonDocument.Parse(response);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("findings", out var findings)
                || findings.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            ModelFinding[] valid = [.. findings.EnumerateArray().Select(ParseFinding).OfType<ModelFinding>()];
            return new ParsedResponse(valid, findings.GetArrayLength() - valid.Length);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static ModelFinding? ParseFinding(JsonElement element)
    {
        try
        {
            return element.Deserialize<ModelFinding>(Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string[] Names<T>() where T : struct, Enum =>
        [.. Enum.GetNames<T>().Select(name => name.ToLowerInvariant())];
}

public record ParsedResponse(IReadOnlyList<ModelFinding> Findings, int Malformed);

public record ModelFinding(
    int Line,
    string Quote,
    FindingCategory Category,
    Severity Severity,
    string Message,
    string? Suggestion = null);
