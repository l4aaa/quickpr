namespace QuickPR.Application.Features.Reviews.RequeuePendingReviews;

public interface IPendingReviews
{
    Task<IReadOnlyList<Guid>> List(CancellationToken cancellationToken);

    Task MarkQueued(Guid reviewId, CancellationToken cancellationToken);
}
