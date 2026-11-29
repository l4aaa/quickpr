using QuickPR.Application.Features.Reviews.Shared;

namespace QuickPR.Application.Features.Reviews.ProcessReview;

public class ProcessReviewHandler(IReviewStore store, IReviewPipeline pipeline)
{
    public async Task<ProcessReviewResult> Handle(ProcessReviewCommand command, CancellationToken cancellationToken)
    {
        var review = await store.Find(command.ReviewId, cancellationToken);
        if (review is null)
        {
            return ProcessReviewResult.NotFound;
        }

        if (review.IsFinished)
        {
            return ProcessReviewResult.AlreadyFinished;
        }

        review.Start();
        await store.Save(cancellationToken);

        if (await pipeline.Run(review, cancellationToken) is { } skipReason)
        {
            review.Skip(skipReason);
            await store.Save(cancellationToken);
            return ProcessReviewResult.Skipped;
        }

        review.Complete();
        await store.Save(cancellationToken);
        return ProcessReviewResult.Completed;
    }
}
