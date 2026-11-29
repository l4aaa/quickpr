namespace QuickPR.Domain.Reviews;

public class Review(Guid id, long pullRequestId, string headSha)
{
    public Guid Id { get; private set; } = id;

    public long PullRequestId { get; private set; } = pullRequestId;

    public string HeadSha { get; private set; } = headSha;

    public ReviewStatus Status { get; private set; } = ReviewStatus.Pending;

    public bool IsCompleted => Status == ReviewStatus.Completed;

    public void Start() => MoveTo(ReviewStatus.Running);

    public void Complete() => MoveTo(ReviewStatus.Completed);

    public void Fail() => MoveTo(ReviewStatus.Failed);

    private void MoveTo(ReviewStatus status) =>
        Status = IsCompleted ? throw new InvalidOperationException($"Review {Id} is already completed") : status;
}
