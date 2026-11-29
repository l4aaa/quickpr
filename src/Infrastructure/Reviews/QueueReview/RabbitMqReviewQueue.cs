using System.Text.Json;
using QuickPR.Application.Reviews.QueueReview;
using QuickPR.Infrastructure.Messaging;
using RabbitMQ.Client;

namespace QuickPR.Infrastructure.Reviews.QueueReview;

public class RabbitMqReviewQueue(RabbitMqConnection rabbitMq) : IReviewQueue
{
    public const string Name = "review.requested";

    private static readonly TimeSpan PublishTimeout = TimeSpan.FromSeconds(5);

    public async Task Publish(Guid reviewId, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(PublishTimeout);

        var connection = await rabbitMq.Get(timeout.Token);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            timeout.Token);
        await channel.QueueDeclareAsync(Name, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: timeout.Token);
        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: Name,
            mandatory: true,
            basicProperties: new BasicProperties { Persistent = true, ContentType = "application/json" },
            body: JsonSerializer.SerializeToUtf8Bytes(new { reviewId }),
            cancellationToken: timeout.Token);
    }
}
