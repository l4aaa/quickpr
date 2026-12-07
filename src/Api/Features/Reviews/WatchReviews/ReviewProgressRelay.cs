using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using QuickPR.Infrastructure.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace QuickPR.Api.Features.Reviews.WatchReviews;

public class ReviewProgressRelay(
    RabbitMqConnection rabbitMq,
    IHubContext<ReviewsHub> hub,
    ILogger<ReviewProgressRelay> logger) : BackgroundService
{
    private static readonly TimeSpan RestartDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Relay(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "Review progress relay stopped, restarting");
                await Task.Delay(RestartDelay, stoppingToken);
            }
        }
    }

    private async Task Relay(CancellationToken stoppingToken)
    {
        var connection = await rabbitMq.Get(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        channel.ChannelShutdownAsync += (_, _) =>
        {
            closed.TrySetResult();
            return Task.CompletedTask;
        };

        await ReviewProgressExchange.Declare(channel, stoppingToken);
        var queue = await channel.QueueDeclareAsync(exclusive: true, cancellationToken: stoppingToken);
        await channel.QueueBindAsync(queue.QueueName, ReviewProgressExchange.Name, "", cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, delivery) => Forward(delivery.Body, stoppingToken);
        await channel.BasicConsumeAsync(queue.QueueName, autoAck: true, consumer, stoppingToken);

        await closed.Task.WaitAsync(stoppingToken);
        throw new InvalidOperationException("RabbitMQ closed the review progress channel");
    }

    private async Task Forward(ReadOnlyMemory<byte> body, CancellationToken stoppingToken)
    {
        ReviewProgressMessage? message;
        try
        {
            message = JsonSerializer.Deserialize<ReviewProgressMessage>(body.Span, ReviewProgressExchange.Json);
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Dropping a malformed review progress event");
            return;
        }

        if (message is not null)
        {
            await hub.Clients.Group(ReviewsHub.Group(message.RepositoryId))
                .SendAsync(ReviewsHub.ProgressEvent, message, stoppingToken);
        }
    }
}
