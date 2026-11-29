namespace QuickPR.Application.Reviews.FailReview;

public class FailReviewHandler(IFailReviewStore store)
{
    public async Task Handle(FailReviewCommand command, CancellationToken cancellationToken)
    {
        var review = await store.Find(command.ReviewId, cancellationToken);
        if (review is null || review.IsCompleted)
        {
            return;
        }

        review.Fail();
        await store.Save(cancellationToken);
    }
}
