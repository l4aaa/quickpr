using QuickPR.Application.Features.Reviews.QueueReview;
using StackExchange.Redis;

namespace QuickPR.Infrastructure.Features.Reviews.QueueReview;

internal class RedisReviewLock(IConnectionMultiplexer redis) : IReviewLock
{
    private static readonly TimeSpan Expiry = TimeSpan.FromSeconds(30);

    public async Task<IAsyncDisposable?> TryAcquire(long pullRequestId, string headSha)
    {
        var database = redis.GetDatabase();
        var key = $"review-lock:{pullRequestId}:{headSha}";
        var token = Guid.NewGuid().ToString();

        return await database.LockTakeAsync(key, token, Expiry) ? new HeldLock(database, key, token) : null;
    }

    private sealed class HeldLock(IDatabase database, string key, string token) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() => await database.LockReleaseAsync(key, token);
    }
}
