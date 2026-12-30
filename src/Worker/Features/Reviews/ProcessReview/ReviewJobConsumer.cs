using System.Globalization;
using System.Text.Json;
using QuickPR.Application.Features.Reviews.FailReview;
using QuickPR.Application.Features.Reviews.ProcessReview;
using QuickPR.Application.Features.Reviews.Shared;
using QuickPR.Infrastructure;
using QuickPR.Infrastructure.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace QuickPR.Worker.Features.Reviews.ProcessReview;

public class ReviewJobConsumer(
    RabbitMqConnection rabbitMq,
    IServiceScopeFactory scopes,
    ReviewRetryPolicy retryPolicy,
    ILogger<ReviewJobConsumer> logger) : BackgroundService
{
    private const string AttemptHeader = "x-attempt";
    private static readonly TimeSpan MigrationCheckInterval = TimeSpan.FromSeconds(1);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        RespectRequiredConstructorParameters = true
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await scopes.WaitForMigrations(MigrationCheckInterval, stoppingToken);
        var connection = await rabbitMq.Get(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        var closed = new TaskCompletionSource<ShutdownEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        channel.ChannelShutdownAsync += (_, reason) =>
        {
            closed.TrySetResult(reason);
            return Task.CompletedTask;
        };
        await channel.Declare(ReviewQueues.Requested, stoppingToken);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, delivery) => Receive(channel, delivery, stoppingToken);
        await channel.BasicConsumeAsync(ReviewQueues.Requested.Name, autoAck: false, consumer, stoppingToken);

        var reason = await closed.Task.WaitAsync(stoppingToken);
        throw new InvalidOperationException($"RabbitMQ closed the review channel ({reason.ReplyCode} {reason.ReplyText})");
    }

    private async Task Receive(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken stoppingToken)
    {
        var body = delivery.Body.ToArray();
        try
        {
            await Handle(body, ReadAttempt(delivery.BasicProperties), stoppingToken);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Stopping, the unacknowledged job will be redelivered");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Could not settle a review job, returning it to the queue");
            await Task.Delay(retryPolicy.Delay, stoppingToken);
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, stoppingToken);
        }
    }

    private async Task Handle(byte[] body, int attempt, CancellationToken cancellationToken)
    {
        if (Parse(body) is not { } command)
        {
            logger.LogError("Dead-lettering a malformed review job");
            await TryPublish(ReviewQueues.Dead, body, attempt, expiration: null, cancellationToken);
            return;
        }

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<ProcessReviewHandler>()
                .Handle(command, cancellationToken);
            logger.LogInformation("Review {ReviewId}: {Result}", command.ReviewId, result);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Review {ReviewId} failed on attempt {Attempt}", command.ReviewId, attempt);
            var nextAttempt = exception is GitHubRateLimitedException ? attempt : attempt + 1;
            if (nextAttempt <= retryPolicy.MaxAttempts
                && await TryPublish(ReviewQueues.Retry, body, nextAttempt, retryPolicy.Delay, cancellationToken))
            {
                return;
            }

            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<FailReviewHandler>()
                .Handle(new FailReviewCommand(command.ReviewId), cancellationToken);
            await TryPublish(ReviewQueues.Dead, body, attempt, expiration: null, cancellationToken);
        }
    }

    private async Task<bool> TryPublish(
        QueueDefinition queue, byte[] body, int attempt, TimeSpan? expiration, CancellationToken cancellationToken)
    {
        try
        {
            await Publish(queue, body, attempt, expiration, cancellationToken);
            return true;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Could not publish a review job to {Queue}", queue.Name);
            return false;
        }
    }

    private Task Publish(
        QueueDefinition queue, byte[] body, int attempt, TimeSpan? expiration, CancellationToken cancellationToken)
    {
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            Headers = new Dictionary<string, object?> { [AttemptHeader] = attempt }
        };
        if (expiration is { } delay)
        {
            properties.Expiration = ((long)delay.TotalMilliseconds).ToString(CultureInfo.InvariantCulture);
        }

        return rabbitMq.PublishConfirmed(queue, body, properties, cancellationToken);
    }

    private static int ReadAttempt(IReadOnlyBasicProperties properties) =>
        properties.Headers?.TryGetValue(AttemptHeader, out var value) == true && value is int attempt ? attempt : 1;

    private static ProcessReviewCommand? Parse(byte[] body)
    {
        try
        {
            return JsonSerializer.Deserialize<ProcessReviewCommand>(body, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
