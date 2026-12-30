using QuickPR.Application.Features.Reviews.Shared;
using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.FailReview;

public class FailReviewHandler(IReviewStore store, IReviewProgress progress, IReviewCheck check, TimeProvider time)
{
    private static readonly CheckOutcome Failed = new(
        "QuickPR could not review this commit",
        "The review failed. Push a new commit, or close and reopen the pull request, to try again.");

    public async Task Handle(FailReviewCommand command, CancellationToken cancellationToken)
    {
        var review = await store.Find(command.ReviewId, cancellationToken);
        if (review is null || review.IsFinished)
        {
            return;
        }

        await check.Complete(review.Id, Failed, cancellationToken);
        review.Fail(time.GetUtcNow());
        await store.Save(cancellationToken);
        await progress.Report(new ReviewProgress(review.Id, ReviewStatus.Failed), cancellationToken);
    }
}
