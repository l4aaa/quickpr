namespace QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;

public interface IFeedbackExamples
{
    Task<IReadOnlyList<IReadOnlyList<FeedbackExample>>> SimilarTo(
        IReadOnlyList<DiffChunk> chunks, CancellationToken cancellationToken);
}

public record FeedbackExample(string LineText, string Message, bool Helpful, string? Reason);
