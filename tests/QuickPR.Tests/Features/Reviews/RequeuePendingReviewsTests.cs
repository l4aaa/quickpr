using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Reviews.RequeuePendingReviews;
using QuickPR.Domain.PullRequests;
using QuickPR.Domain.Repositories;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure;
using QuickPR.Infrastructure.Features.Reviews.RequeuePendingReviews;
using QuickPR.Infrastructure.Messaging;
using QuickPR.Infrastructure.Persistence;
using RabbitMQ.Client;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class RequeuePendingReviewsTests(ApiFixture api)
{
    [Fact]
    public async Task Publishes_reviews_left_pending_and_marks_them_queued()
    {
        var pending = await GivenReview(ReviewStatus.Pending);
        var queued = await GivenReview(ReviewStatus.Queued);
        await DrainQueue();

        await using var services = new ServiceCollection()
            .AddLogging()
            .AddSharedInfrastructure(api.ConnectionString)
            .AddRequeuePendingReviews()
            .BuildServiceProvider();
        await using (var scope = services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<RequeuePendingReviewsHandler>().Handle(CancellationToken.None);
        }

        var published = await DrainQueue();
        Assert.Contains(pending, published);
        Assert.DoesNotContain(queued, published);
        Assert.Equal(ReviewStatus.Queued, await Status(pending));
        Assert.Equal(ReviewStatus.Queued, await Status(queued));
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

    private async Task<ReviewStatus> Status(Guid reviewId)
    {
        await using var scope = api.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<QuickPrDbContext>().Reviews
            .Where(review => review.Id == reviewId).Select(review => review.Status).SingleAsync();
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
}
