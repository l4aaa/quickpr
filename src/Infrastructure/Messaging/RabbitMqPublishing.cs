using RabbitMQ.Client;

namespace QuickPR.Infrastructure.Messaging;

public static class RabbitMqPublishing
{
    private static readonly TimeSpan PublishTimeout = TimeSpan.FromSeconds(5);

    public static async Task PublishConfirmed(
        this RabbitMqConnection rabbitMq,
        QueueDefinition queue,
        ReadOnlyMemory<byte> body,
        BasicProperties properties,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(PublishTimeout);

        var connection = await rabbitMq.Get(timeout.Token);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            timeout.Token);
        await channel.Declare(queue, timeout.Token);

        properties.Persistent = true;
        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: queue.Name,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: timeout.Token);
    }

    public static Task Declare(this IChannel channel, QueueDefinition queue, CancellationToken cancellationToken) =>
        channel.QueueDeclareAsync(queue.Name, durable: true, exclusive: false, autoDelete: false,
            arguments: queue.Arguments, cancellationToken: cancellationToken);
}

public record QueueDefinition(string Name, IDictionary<string, object?>? Arguments = null);
