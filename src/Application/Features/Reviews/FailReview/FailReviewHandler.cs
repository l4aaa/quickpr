using QuickPR.Application.Features.Reviews.Shared;

namespace QuickPR.Application.Features.Reviews.FailReview;

public class FailReviewHandler(IReviewStore store)
{
    public async Task Handle(FailReviewCommand command, CancellationToken cancellationToken)
    {
        var review = await store.Find(command.ReviewId, cancellationToken);
        if (review is null || review.IsFinished)
        {
            return;
        }

        review.Fail();
        await store.Save(cancellationToken);
    }
}
