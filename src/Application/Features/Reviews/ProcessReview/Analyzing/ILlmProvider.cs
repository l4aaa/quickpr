namespace QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;

public interface ILlmProvider
{
    Task<string> CompleteJson(LlmRequest request, CancellationToken cancellationToken);
}

public record LlmRequest(string Instructions, string Input, string JsonSchema);
