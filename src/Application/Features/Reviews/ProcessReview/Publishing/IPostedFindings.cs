namespace QuickPR.Application.Features.Reviews.ProcessReview.Publishing;

public interface IPostedFindings
{
    Task<IReadOnlySet<(string Path, string LineText)>> On(long pullRequestId, CancellationToken cancellationToken);
}
