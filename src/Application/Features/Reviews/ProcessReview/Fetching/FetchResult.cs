using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.ProcessReview.Fetching;

public record FetchResult(SkipReason? SkipReason, IReadOnlyList<ReviewableFile> Files)
{
    public static FetchResult Skip(SkipReason reason) => new(reason, []);
}

public record ReviewableFile(string Path, string Patch);
