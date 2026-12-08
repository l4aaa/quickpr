namespace QuickPR.Domain.Reviews;

public class Review(Guid id, long pullRequestId, string headSha)
{
    public Guid Id { get; private set; } = id;

    public long PullRequestId { get; private set; } = pullRequestId;

    public string HeadSha { get; private set; } = headSha;

    public ReviewStatus Status { get; private set; } = ReviewStatus.Pending;

    public SkipReason? SkipReason { get; private set; }

    public DateTimeOffset? StartedAt { get; private set; }

    public DateTimeOffset? FinishedAt { get; private set; }

    public bool IsFinished => Status is ReviewStatus.Completed or ReviewStatus.Skipped;

    public void Start(DateTimeOffset at)
    {
        MoveTo(ReviewStatus.Running);
        StartedAt = at;
        FinishedAt = null;
    }

    public void Complete(DateTimeOffset at) => Finish(ReviewStatus.Completed, at);

    public void Fail(DateTimeOffset at) => Finish(ReviewStatus.Failed, at);

    public void Skip(SkipReason reason, DateTimeOffset at)
    {
        Finish(ReviewStatus.Skipped, at);
        SkipReason = reason;
    }

    private void Finish(ReviewStatus status, DateTimeOffset at)
    {
        MoveTo(status);
        FinishedAt = at;
    }

    private void MoveTo(ReviewStatus status) =>
        Status = IsFinished ? throw new InvalidOperationException($"Review {Id} is already finished") : status;
}
