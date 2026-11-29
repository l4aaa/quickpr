using QuickPR.Application.Features.Reviews.ProcessReview.Fetching;

namespace QuickPR.Infrastructure.Features.Reviews.ProcessReview;

internal static class ReviewTargetNames
{
    public static (string Owner, string Name) Repository(this ReviewTarget target)
    {
        var parts = target.RepositoryFullName.Split('/', 2);
        return (parts[0], parts[1]);
    }
}
