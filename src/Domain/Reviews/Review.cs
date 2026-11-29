namespace QuickPR.Domain.Reviews;

public class Review(Guid id, long pullRequestId, string headSha)
{
    public Guid Id { get; private set; } = id;

    public long PullRequestId { get; private set; } = pullRequestId;

    public string HeadSha { get; private set; } = headSha;

    public ReviewStatus Status { get; private set; } = ReviewStatus.Pending;

    public SkipReason? SkipReason { get; private set; }

    public bool IsFinished => Status is ReviewStatus.Completed or ReviewStatus.Skipped;

    public void Start() => MoveTo(ReviewStatus.Running);

    public void Complete() => MoveTo(ReviewStatus.Completed);

    public void Fail() => MoveTo(ReviewStatus.Failed);

    public void Skip(SkipReason reason)
    {
        MoveTo(ReviewStatus.Skipped);
        SkipReason = reason;
    }

    private void MoveTo(ReviewStatus status) =>
        Status = IsFinished ? throw new InvalidOperationException($"Review {Id} is already finished") : status;
}
