namespace QuickPR.Application.Features.Reviews.Shared;

public interface IReviewCheck
{
    Task Start(Guid reviewId, CancellationToken cancellationToken);

    Task Complete(Guid reviewId, CheckOutcome outcome, CancellationToken cancellationToken);
}

public record CheckOutcome(string Title, string Summary);
