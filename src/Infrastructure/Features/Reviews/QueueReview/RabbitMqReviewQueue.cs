using System.Text.Json;
using QuickPR.Application.Features.Reviews.QueueReview;
using QuickPR.Infrastructure.Messaging;
using RabbitMQ.Client;

namespace QuickPR.Infrastructure.Features.Reviews.QueueReview;

internal class RabbitMqReviewQueue(RabbitMqConnection rabbitMq) : IReviewQueue
{
    public Task Publish(Guid reviewId, CancellationToken cancellationToken) =>
        rabbitMq.PublishConfirmed(
            ReviewQueues.Requested,
            JsonSerializer.SerializeToUtf8Bytes(new { reviewId }),
            new BasicProperties { ContentType = "application/json" },
            cancellationToken);
}
