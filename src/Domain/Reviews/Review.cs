namespace QuickPR.Domain.Reviews;

public class Review(Guid id, long pullRequestId, string headSha)
{
    public Guid Id { get; private set; } = id;

    public long PullRequestId { get; private set; } = pullRequestId;

    public string HeadSha { get; private set; } = headSha;

    public ReviewStatus Status { get; private set; } = ReviewStatus.Pending;

    public void MarkQueued() => Status = ReviewStatus.Queued;
}
