using System.Text.Json;
using System.Text.Json.Serialization;
using QuickPR.Domain.Reviews;
using RabbitMQ.Client;

namespace QuickPR.Infrastructure.Messaging;

public static class ReviewProgressExchange
{
    public const string Name = "review.progress";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static Task Declare(IChannel channel, CancellationToken cancellationToken) =>
        channel.ExchangeDeclareAsync(Name, ExchangeType.Fanout, durable: true, cancellationToken: cancellationToken);
}

public record ReviewProgressMessage(
    Guid ReviewId,
    long RepositoryId,
    ReviewStatus Status,
    int? ChunksDone,
    int? Chunks);
