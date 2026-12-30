using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Reviews.QueueReview;
using QuickPR.Application.Features.Reviews.Shared;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Messaging;
using QuickPR.Infrastructure.Persistence;
using RabbitMQ.Client;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class QueueReviewTests(ApiFixture api) : IAsyncLifetime
{
    private readonly long _id = Random.Shared.NextInt64(1, long.MaxValue);

    public async Task InitializeAsync() => await DrainQueue();

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData("opened")]
    [InlineData("reopened")]
    [InlineData("synchronize")]
    [InlineData("ready_for_review")]
    public async Task Creates_a_queued_review_and_publishes_its_job(string action)
    {
        var response = await Deliver(api, NewDelivery(), Payload(action));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var review = Assert.Single(await Reviews());
        Assert.Equal(ReviewStatus.Queued, review.Status);
        Assert.Equal([review.Id], await DrainQueue());
    }

    [Fact]
    public async Task Redelivery_and_a_second_event_for_the_same_commit_add_nothing()
    {
        var delivery = NewDelivery();

        await Deliver(api, delivery, Payload("opened"));
        await Deliver(api, delivery, Payload("opened"));
        var response = await Deliver(api, NewDelivery(), Payload("reopened"));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Single(await Reviews());
        Assert.Single(await DrainQueue());
    }

    [Fact]
    public async Task A_new_commit_gets_its_own_review()
    {
        await Deliver(api, NewDelivery(), Payload("opened", sha: "first"));
        await Deliver(api, NewDelivery(), Payload("synchronize", sha: "second"));

        Assert.Equal(2, (await Reviews()).Count);
        Assert.Equal(2, (await DrainQueue()).Count);
    }

    [Theory]
    [InlineData(ReviewStatus.Skipped, SkipReason.Closed, ReviewStatus.Queued)]
    [InlineData(ReviewStatus.Skipped, SkipReason.Draft, ReviewStatus.Queued)]
    [InlineData(ReviewStatus.Failed, null, ReviewStatus.Queued)]
    [InlineData(ReviewStatus.Skipped, SkipReason.Outdated, ReviewStatus.Queued)]
    [InlineData(ReviewStatus.Skipped, SkipReason.TooManyLines, ReviewStatus.Skipped)]
    [InlineData(ReviewStatus.Completed, null, ReviewStatus.Completed)]
    public async Task A_closed_or_failed_review_is_queued_again_for_the_same_commit(
        ReviewStatus finished, SkipReason? reason, ReviewStatus expected)
    {
        await Deliver(api, NewDelivery(), Payload("opened"));
        await DrainQueue();
        await SetStatus(finished, reason);

        var response = await Deliver(api, NewDelivery(), Payload("reopened"));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var review = Assert.Single(await Reviews());
        Assert.Equal(expected, review.Status);
        Assert.Equal(expected == ReviewStatus.Queued ? 1 : 0, (await DrainQueue()).Count);
        Assert.Equal(expected == ReviewStatus.Queued ? null : reason, review.SkipReason);
    }

    [Fact]
    public async Task Force_pushing_back_to_an_outdated_commit_queues_it_again()
    {
        await Deliver(api, NewDelivery(), Payload("opened", sha: "first"));
        await SetStatus(ReviewStatus.Skipped, SkipReason.Outdated);
        await Deliver(api, NewDelivery(), Payload("synchronize", sha: "second"));
        await DrainQueue();

        await Deliver(api, NewDelivery(), Payload("synchronize", sha: "first"));

        Assert.Single(await DrainQueue());
    }

    [Theory]
    [InlineData("closed", "closed")]
    [InlineData("labeled", "open")]
    [InlineData("opened", "closed")]
    public async Task Ignored_pull_requests_are_not_queued(string action, string state)
    {
        var response = await Deliver(api, NewDelivery(), Payload(action, state: state));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Empty(await Reviews());
        Assert.Empty(await DrainQueue());
    }

    [Theory]
    [InlineData(true, "User")]
    [InlineData(false, "Bot")]
    public async Task Draft_and_bot_pull_requests_are_queued_so_the_worker_can_explain_the_skip(bool draft, string author)
    {
        var response = await Deliver(api, NewDelivery(), Payload("opened", draft: draft, author: author));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(ReviewStatus.Queued, Assert.Single(await Reviews()).Status);
        Assert.Single(await DrainQueue());
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("not json")]
    [InlineData("""{"action":"opened","pull_request":null,"repository":null,"installation":null}""")]
    public async Task Invalid_pull_request_payload_is_rejected(string body)
    {
        var response = await Deliver(api, NewDelivery(), body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Failed_publish_leaves_the_review_pending_so_redelivery_retries()
    {
        var delivery = NewDelivery();
        await using var broken = api.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<IReviewQueue, FailingQueue>()));

        await Assert.ThrowsAnyAsync<Exception>(async () =>
            (await Deliver(broken, delivery, Payload("opened"))).EnsureSuccessStatusCode());
        Assert.Equal(ReviewStatus.Pending, Assert.Single(await Reviews()).Status);

        var retry = await Deliver(api, delivery, Payload("opened"));

        Assert.Equal(HttpStatusCode.Accepted, retry.StatusCode);
        Assert.Equal(ReviewStatus.Queued, Assert.Single(await Reviews()).Status);
        Assert.Single(await DrainQueue());
    }

    [Fact]
    public async Task Queueing_does_not_overwrite_progress_made_while_the_job_was_published()
    {
        await using var racing = api.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<IReviewQueue>(
                provider => new WorkerWinsQueue(provider.GetRequiredService<IServiceScopeFactory>()))));

        var response = await Deliver(racing, NewDelivery(), Payload("opened"));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(ReviewStatus.Running, Assert.Single(await Reviews()).Status);
    }

    [Fact]
    public async Task Delivery_is_refused_while_the_same_commit_is_locked()
    {
        var reviewLock = api.Services.GetRequiredService<IReviewLock>();
        await using var held = await reviewLock.TryAcquire(_id, "head");

        var response = await Deliver(api, NewDelivery(), Payload("opened"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Empty(await Reviews());
    }

    [Fact]
    public async Task Simultaneous_deliveries_create_one_review_and_one_job()
    {
        await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Deliver(api, NewDelivery(), Payload("opened"))));

        Assert.Single(await Reviews());
        Assert.Single(await DrainQueue());
    }

    private static string NewDelivery() => Guid.NewGuid().ToString();

    private static Task<HttpResponseMessage> Deliver(WebApplicationFactory<Program> app, string delivery, string body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/webhooks/github")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-GitHub-Event", "pull_request");
        request.Headers.Add("X-GitHub-Delivery", delivery);
        request.Headers.Add("X-Hub-Signature-256", ApiFixture.Sign(ApiFixture.Secret, body));

        return app.CreateClient().SendAsync(request);
    }

    private string Payload(
        string action, string sha = "head", string state = "open", bool draft = false, string author = "User") =>
        JsonSerializer.Serialize(new
        {
            action,
            pull_request = new
            {
                id = _id, number = 1, title = "Title", state, draft, user = new { type = author }, head = new { sha }
            },
            repository = new { id = _id, full_name = "owner/repo" },
            installation = new { id = 1 }
        });

    private async Task<List<Review>> Reviews()
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickPrDbContext>();

        return await db.Reviews.Where(review => review.PullRequestId == _id).ToListAsync();
    }

    private async Task SetStatus(ReviewStatus status, SkipReason? reason)
    {
        await using var scope = api.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<QuickPrDbContext>().Reviews
            .Where(review => review.PullRequestId == _id)
            .ExecuteUpdateAsync(update => update
                .SetProperty(review => review.Status, status)
                .SetProperty(review => review.SkipReason, reason));
    }

    private async Task<List<Guid>> DrainQueue()
    {
        await using var connection = await new ConnectionFactory { Uri = new Uri(api.RabbitMqConnectionString) }
            .CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.Declare(ReviewQueues.Requested, CancellationToken.None);

        var reviewIds = new List<Guid>();
        while (await channel.BasicGetAsync(ReviewQueues.Requested.Name, autoAck: true) is { } message)
        {
            using var json = JsonDocument.Parse(message.Body);
            reviewIds.Add(json.RootElement.GetProperty("reviewId").GetGuid());
        }

        return reviewIds;
    }

    private sealed class WorkerWinsQueue(IServiceScopeFactory scopes) : IReviewQueue
    {
        public async Task Publish(Guid reviewId, CancellationToken cancellationToken)
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<QuickPrDbContext>().Reviews
                .Where(review => review.Id == reviewId)
                .ExecuteUpdateAsync(
                    update => update.SetProperty(review => review.Status, ReviewStatus.Running), cancellationToken);
        }
    }

    private sealed class FailingQueue : IReviewQueue
    {
        public Task Publish(Guid reviewId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Broker unavailable");
    }
}
