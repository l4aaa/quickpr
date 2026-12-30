namespace QuickPR.Tests;

[AttributeUsage(AttributeTargets.Method)]
public sealed class EvaluationFactAttribute : FactAttribute
{
    public const string OllamaUrlVariable = "QUICKPR_EVALUATION_OLLAMA_URL";

    public EvaluationFactAttribute()
    {
        if (string.IsNullOrEmpty(OllamaUrl))
        {
            Skip = $"Set {OllamaUrlVariable} to run";
        }
    }

    public static string? OllamaUrl => Environment.GetEnvironmentVariable(OllamaUrlVariable);
}
