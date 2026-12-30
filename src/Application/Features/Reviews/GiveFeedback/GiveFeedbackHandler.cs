using QuickPR.Application.Features.Repositories.Shared;
using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.GiveFeedback;

public class GiveFeedbackHandler(IRepositoryAccess access, IFindingFeedbackStore store)
{
    public async Task<GiveFeedbackResult> Handle(GiveFeedbackCommand command, CancellationToken cancellationToken)
    {
        if (!await access.CanAdminister(command.UserAccessToken, command.RepositoryId, cancellationToken))
        {
            return GiveFeedbackResult.Forbidden;
        }

        if (!await store.AcceptsFeedback(command.RepositoryId, command.FindingId, cancellationToken))
        {
            return GiveFeedbackResult.NotFound;
        }

        if (FindingFeedback.Create(command.FindingId, command.UserId, command.Helpful, command.Reason) is not { } feedback)
        {
            return GiveFeedbackResult.Invalid;
        }

        await store.Save(feedback, cancellationToken);
        return GiveFeedbackResult.Saved;
    }
}
