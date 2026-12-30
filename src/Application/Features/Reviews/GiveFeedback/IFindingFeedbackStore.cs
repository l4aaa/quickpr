using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.GiveFeedback;

public interface IFindingFeedbackStore
{
    Task<bool> AcceptsFeedback(long repositoryId, Guid findingId, CancellationToken cancellationToken);

    Task Save(FindingFeedback feedback, CancellationToken cancellationToken);
}
