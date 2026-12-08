using QuickPR.Application.Features.Reviews.Shared;
using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.ProcessReview;

public class ProcessReviewHandler(
    IReviewStore store,
    IReviewPipeline pipeline,
    IReviewProgress progress,
    TimeProvider time)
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

        review.Start(time.GetUtcNow());
        await Save(review, cancellationToken);

        var result = ProcessReviewResult.Completed;
        if (await pipeline.Run(review, cancellationToken) is { } skipReason)
        {
            review.Skip(skipReason, time.GetUtcNow());
            result = ProcessReviewResult.Skipped;
        }
        else
        {
            review.Complete(time.GetUtcNow());
        }

        await Save(review, cancellationToken);
        return result;
    }

    private async Task Save(Review review, CancellationToken cancellationToken)
    {
        await store.Save(cancellationToken);
        await progress.Report(new ReviewProgress(review.Id, review.Status), cancellationToken);
    }
}
