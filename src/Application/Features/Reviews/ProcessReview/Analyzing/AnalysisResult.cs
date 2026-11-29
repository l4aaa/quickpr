using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;

public record AnalysisResult(
    IReadOnlyList<Finding> Findings,
    int ReviewedChunks,
    int FailedChunks,
    int OmittedChunks,
    int RejectedFindings);
