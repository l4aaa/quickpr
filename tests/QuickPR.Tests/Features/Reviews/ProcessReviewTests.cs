using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using QuickPR.Application.Features.Reviews.ProcessReview;
using QuickPR.Application.Features.Reviews.Shared;
using QuickPR.Domain.PullRequests;
using QuickPR.Domain.Repositories;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure;
using QuickPR.Infrastructure.Messaging;
using QuickPR.Infrastructure.Persistence;
using QuickPR.Worker.Features.Reviews.ProcessReview;
using RabbitMQ.Client;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class ProcessReviewTests(ApiFixture api) : IAsyncLifetime
{
    private static readonly QueueDefinition[] Queues = [ReviewQueues.Requested, ReviewQueues.Retry, ReviewQueues.Dead];

    private readonly FakePipeline _pipeline = new();
    private readonly FakeCheck _check = new();
    private IConnection _connection = null!;
    private IChannel _channel = null!;

    public async Task InitializeAsync()
    {
        _ = api.Services;
        _connection = await new ConnectionFactory { Uri = new Uri(api.RabbitMqConnectionString) }.CreateConnectionAsync();
        _channel = await _connection.CreateChannelAsync();
        foreach (var queue in Queues)
        {
            await _channel.Declare(queue, CancellationToken.None);
            await _channel.QueuePurgeAsync(queue.Name);
        }
    }

    public async Task DisposeAsync()
    {
        foreach (var queue in Queues)
        {
            await _channel.QueueDeleteAsync(queue.Name);
        }

        await _channel.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Theory]
    [InlineData(ReviewStatus.Pending)]
    [InlineData(ReviewStatus.Queued)]
    [InlineData(ReviewStatus.Running)]
    [InlineData(ReviewStatus.Failed)]
    public async Task Runs_an_unfinished_review_and_completes_it(ReviewStatus initial)
    {
        var reviewId = await GivenReview(initial);
        ReviewStatus? whileRunning = null;
        _pipeline.OnRun = async _ => whileRunning = await Status(reviewId);

        await using (var worker = await StartWorker())
        {
            await Send(reviewId);
            await Eventually(async () => await Status(reviewId) == ReviewStatus.Completed);
        }

        Assert.Equal(ReviewStatus.Running, whileRunning);
        Assert.Equal(1, _pipeline.Runs);
        await AssertQueuesEmpty();
    }

    [Theory]
    [InlineData(null, "completed")]
    [InlineData(SkipReason.Draft, "skipped")]
    public async Task Publishes_progress_and_records_when_the_review_ran(SkipReason? outcome, string finalStatus)
    {
        var reviewId = await GivenReview(ReviewStatus.Queued);
        _pipeline.Outcome = outcome;
        await ReviewProgressExchange.Declare(_channel, CancellationToken.None);
        var progressQueue = (await _channel.QueueDeclareAsync(exclusive: true)).QueueName;
        await _channel.QueueBindAsync(progressQueue, ReviewProgressExchange.Name, "");

        await using (var worker = await StartWorker())
        {
            await Send(reviewId);
            await Eventually(async () => await _channel.MessageCountAsync(progressQueue) == 2);
        }

        var repositoryId = await RepositoryOf(reviewId);
        foreach (var status in new[] { "running", finalStatus })
        {
            using var message = JsonDocument.Parse((await _channel.BasicGetAsync(progressQueue, autoAck: true))!.Body);
            Assert.Equal((reviewId, repositoryId, status),
                (message.RootElement.GetProperty("reviewId").GetGuid(),
                    message.RootElement.GetProperty("repositoryId").GetInt64(),
                    message.RootElement.GetProperty("status").GetString()));
        }

        await using var scope = api.Services.CreateAsyncScope();
        var review = await scope.ServiceProvider.GetRequiredService<QuickPrDbContext>().Reviews.AsNoTracking()
            .SingleAsync(r => r.Id == reviewId);
        Assert.NotNull(review.StartedAt);
        Assert.True(review.FinishedAt >= review.StartedAt);
    }

    [Fact]
    public async Task A_duplicate_job_does_not_run_a_completed_review_again()
    {
        var first = await GivenReview(ReviewStatus.Queued);
        var second = await GivenReview(ReviewStatus.Queued);

        await using (var worker = await StartWorker())
        {
            await Send(first);
            await Send(first);
            await Send(second);
            await Eventually(async () => await Status(second) == ReviewStatus.Completed);
        }

        Assert.Equal(2, _pipeline.Runs);
        await AssertQueuesEmpty();
    }

    [Fact]
    public async Task A_skipped_review_keeps_its_reason_and_is_not_run_again()
    {
        var skipped = await GivenReview(ReviewStatus.Queued);
        var next = await GivenReview(ReviewStatus.Queued);
        _pipeline.Outcome = SkipReason.TooManyLines;

        await using (var worker = await StartWorker())
        {
            await Send(skipped);
            await Send(skipped);
            await Send(next);
            await Eventually(async () => await Status(next) == ReviewStatus.Skipped);
        }

        await using var scope = api.Services.CreateAsyncScope();
        var review = await scope.ServiceProvider.GetRequiredService<QuickPrDbContext>().Reviews.FindAsync(skipped);
        Assert.Equal((ReviewStatus.Skipped, SkipReason.TooManyLines), (review!.Status, review.SkipReason!.Value));
        Assert.Equal(2, _pipeline.Runs);
        await AssertQueuesEmpty();
    }

    [Fact]
    public async Task A_failed_attempt_is_retried()
    {
        var reviewId = await GivenReview(ReviewStatus.Queued);
        _pipeline.OnRun = run => run == 1 ? throw new InvalidOperationException("transient") : Task.CompletedTask;

        await using (var worker = await StartWorker())
        {
            await Send(reviewId);
            await Eventually(async () => await Status(reviewId) == ReviewStatus.Completed);
        }

        Assert.Equal(2, _pipeline.Runs);
        await AssertQueuesEmpty();
    }

    [Fact]
    public async Task Waiting_for_a_GitHub_rate_limit_does_not_use_up_attempts()
    {
        var reviewId = await GivenReview(ReviewStatus.Queued);
        _pipeline.OnRun = run => run <= 4 ? throw new GitHubRateLimitedException() : Task.CompletedTask;

        await using (var worker = await StartWorker())
        {
            await Send(reviewId);
            await Eventually(async () => await Status(reviewId) == ReviewStatus.Completed);
        }

        Assert.Equal(5, _pipeline.Runs);
        Assert.Empty(_check.Completed);
        await AssertQueuesEmpty();
    }

    [Fact]
    public async Task The_last_failed_attempt_fails_the_review_and_dead_letters_the_job()
    {
        var reviewId = await GivenReview(ReviewStatus.Queued);
        _pipeline.OnRun = _ => throw new InvalidOperationException("permanent");

        await using (var worker = await StartWorker())
        {
            await Send(reviewId);
            await Eventually(async () => await Count(ReviewQueues.Dead) == 1);
        }

        Assert.Equal(3, _pipeline.Runs);
        Assert.Equal((reviewId, "QuickPR could not review this commit"), Assert.Single(_check.Completed));
        Assert.Equal(ReviewStatus.Failed, await Status(reviewId));
        Assert.Equal(0u, await Count(ReviewQueues.Requested));
        Assert.Equal(0u, await Count(ReviewQueues.Retry));
    }

    [Fact]
    public async Task A_failed_attempt_that_cannot_be_retried_fails_the_review_without_running_it_again()
    {
        await BreakPublishing(ReviewQueues.Retry);
        var reviewId = await GivenReview(ReviewStatus.Queued);
        _pipeline.OnRun = _ => throw new InvalidOperationException("transient");

        await using (var worker = await StartWorker())
        {
            await Send(reviewId);
            await Eventually(async () => await Count(ReviewQueues.Dead) == 1);
        }

        Assert.Equal(1, _pipeline.Runs);
        Assert.Equal(ReviewStatus.Failed, await Status(reviewId));
        Assert.Equal(0u, await Count(ReviewQueues.Requested));
    }

    [Fact]
    public async Task A_last_attempt_that_cannot_be_dead_lettered_is_not_run_again()
    {
        await BreakPublishing(ReviewQueues.Dead);
        var reviewId = await GivenReview(ReviewStatus.Queued);
        _pipeline.OnRun = _ => throw new InvalidOperationException("permanent");

        await using (var worker = await StartWorker())
        {
            await Send(reviewId);
            await Eventually(async () => await Status(reviewId) == ReviewStatus.Failed);
        }

        Assert.Equal(3, _pipeline.Runs);
        Assert.Equal(0u, await Count(ReviewQueues.Requested));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("""{"reviewId":"nope"}""")]
    public async Task A_malformed_job_is_dead_lettered_without_blocking_the_queue(string body)
    {
        var reviewId = await GivenReview(ReviewStatus.Queued);

        await using (var worker = await StartWorker())
        {
            await Send(Encoding.UTF8.GetBytes(body));
            await Send(reviewId);
            await Eventually(async () => await Status(reviewId) == ReviewStatus.Completed);
        }

        Assert.Equal(1, _pipeline.Runs);
        Assert.Equal(1u, await Count(ReviewQueues.Dead));
        Assert.Equal(0u, await Count(ReviewQueues.Requested));
    }

    [Fact]
    public async Task A_job_for_an_unknown_review_is_discarded()
    {
        var reviewId = await GivenReview(ReviewStatus.Queued);

        await using (var worker = await StartWorker())
        {
            await Send(Guid.NewGuid());
            await Send(reviewId);
            await Eventually(async () => await Status(reviewId) == ReviewStatus.Completed);
        }

        Assert.Equal(1, _pipeline.Runs);
        await AssertQueuesEmpty();
    }

    [Fact]
    public async Task A_job_interrupted_by_a_shutdown_is_run_by_the_next_worker()
    {
        var reviewId = await GivenReview(ReviewStatus.Queued);
        var started = new TaskCompletionSource();
        _pipeline.OnRunCancellable = async (run, cancellationToken) =>
        {
            if (run == 1)
            {
                started.SetResult();
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
        };

        await using (var worker = await StartWorker())
        {
            await Send(reviewId);
            await started.Task.WaitAsync(TimeSpan.FromSeconds(15));
        }

        Assert.Equal(ReviewStatus.Running, await Status(reviewId));

        await using (var worker = await StartWorker())
        {
            await Eventually(async () => await Status(reviewId) == ReviewStatus.Completed);
        }

        Assert.Equal(2, _pipeline.Runs);
        await AssertQueuesEmpty();
    }

    [Fact]
    public async Task Stops_the_worker_when_the_broker_closes_its_channel()
    {
        var worker = await StartWorker();
        var stopping = new TaskCompletionSource();
        worker.Host.Services.GetRequiredService<IHostApplicationLifetime>()
            .ApplicationStopping.Register(() => stopping.TrySetResult());
        await Eventually(async () => await _channel.ConsumerCountAsync(ReviewQueues.Requested.Name) == 1);

        var connection = await worker.Host.Services.GetRequiredService<RabbitMqConnection>().Get(CancellationToken.None);
        await connection.CloseAsync();

        await stopping.Task.WaitAsync(TimeSpan.FromSeconds(15));
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => worker.Host.StopAsync());
        Assert.StartsWith("RabbitMQ closed the review channel", error.Message);
        worker.Host.Dispose();
    }

    private async Task<Worker> StartWorker()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddSharedInfrastructure(api.ConnectionString);
        builder.Services.AddReviewConsumer(new ReviewRetryPolicy(MaxAttempts: 3, Delay: TimeSpan.FromMilliseconds(200)));
        builder.Services.AddSingleton<IReviewPipeline>(_pipeline);
        builder.Services.AddSingleton<IReviewCheck>(_check);
        var host = builder.Build();
        await host.StartAsync();

        return new Worker(host);
    }

    private async Task<Guid> GivenReview(ReviewStatus status)
    {
        var id = Random.Shared.NextInt64(1, long.MaxValue);
        var review = new Review(Guid.CreateVersion7(), id, "head");

        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickPrDbContext>();
        db.Add(new Repository(id, "owner/repo", 1));
        db.Add(new PullRequest(id, id, 1, "Title"));
        db.Add(review);
        db.Entry(review).Property(r => r.Status).CurrentValue = status;
        await db.SaveChangesAsync();

        return review.Id;
    }

    private async Task<long> RepositoryOf(Guid reviewId)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickPrDbContext>();

        return await (from review in db.Reviews
            join pullRequest in db.PullRequests on review.PullRequestId equals pullRequest.Id
            where review.Id == reviewId
            select pullRequest.RepositoryId).SingleAsync();
    }

    private async Task<ReviewStatus> Status(Guid reviewId)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickPrDbContext>();

        return await db.Reviews.Where(r => r.Id == reviewId).Select(r => r.Status).SingleAsync();
    }

    private Task Send(Guid reviewId) => Send(JsonSerializer.SerializeToUtf8Bytes(new { reviewId }));

    private async Task Send(byte[] body) =>
        await _channel.BasicPublishAsync("", ReviewQueues.Requested.Name, body);

    private async Task BreakPublishing(QueueDefinition queue)
    {
        await _channel.QueueDeleteAsync(queue.Name);
        await _channel.QueueDeclareAsync(queue.Name, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?> { ["x-max-length"] = 1000 });
    }

    private Task<uint> Count(QueueDefinition queue) => _channel.MessageCountAsync(queue.Name);

    private async Task AssertQueuesEmpty()
    {
        foreach (var queue in Queues)
        {
            Assert.Equal(0u, await Count(queue));
        }
    }

    private static async Task Eventually(Func<Task<bool>> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        while (!await condition())
        {
            await Task.Delay(50, timeout.Token);
        }
    }

    private sealed class Worker(IHost host) : IAsyncDisposable
    {
        public IHost Host => host;

        public async ValueTask DisposeAsync()
        {
            await Task.Delay(300);
            await host.StopAsync();
            await ((IAsyncDisposable)host).DisposeAsync();
        }
    }

    private sealed class FakeCheck : IReviewCheck
    {
        public List<(Guid ReviewId, string Title)> Completed { get; } = [];

        public Task Start(Guid reviewId, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task Complete(Guid reviewId, CheckOutcome outcome, CancellationToken cancellationToken)
        {
            Completed.Add((reviewId, outcome.Title));
            return Task.CompletedTask;
        }
    }

    private sealed class FakePipeline : IReviewPipeline
    {
        private int _runs;

        public int Runs => _runs;

        public Func<int, Task> OnRun { get; set; } = _ => Task.CompletedTask;

        public Func<int, CancellationToken, Task>? OnRunCancellable { get; set; }

        public SkipReason? Outcome { get; set; }

        public async Task<SkipReason?> Run(Review review, CancellationToken cancellationToken)
        {
            var run = Interlocked.Increment(ref _runs);

            await (OnRunCancellable?.Invoke(run, cancellationToken) ?? OnRun(run));
            return Outcome;
        }
    }
}
