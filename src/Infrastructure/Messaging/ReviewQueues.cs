namespace QuickPR.Infrastructure.Messaging;

public static class ReviewQueues
{
    public static readonly QueueDefinition Requested = new("review.requested");

    public static readonly QueueDefinition Retry = new("review.retry", new Dictionary<string, object?>
    {
        ["x-dead-letter-exchange"] = "",
        ["x-dead-letter-routing-key"] = Requested.Name
    });

    public static readonly QueueDefinition Dead = new("review.dead");
}
