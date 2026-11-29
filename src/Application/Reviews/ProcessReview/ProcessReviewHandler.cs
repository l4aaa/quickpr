namespace QuickPR.Application.Reviews.ProcessReview;

public class ProcessReviewHandler(IProcessReviewStore store, IReviewPipeline pipeline)
{
    public async Task<ProcessReviewResult> Handle(ProcessReviewCommand command, CancellationToken cancellationToken)
    {
        var review = await store.Find(command.ReviewId, cancellationToken);
        if (review is null)
        {
            return ProcessReviewResult.NotFound;
        }

        if (review.IsCompleted)
        {
            return ProcessReviewResult.AlreadyCompleted;
        }

        review.Start();
        await store.Save(cancellationToken);

        await pipeline.Run(review, cancellationToken);

        review.Complete();
        await store.Save(cancellationToken);
        return ProcessReviewResult.Completed;
    }
}
