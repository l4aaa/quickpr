using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Reviews.Shared;
using QuickPR.Domain.PullRequests;
using QuickPR.Domain.Repositories;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class WatchReviewsTests(ApiFixture api)
{
    private readonly FakeGitHub _github = new();

    [Fact]
    public async Task Requires_sign_in()
    {
        var factory = _github.CreateFactory(api);
        await using var connection = Connect(factory, cookie: null);

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => connection.StartAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, error.StatusCode);
    }

    [Fact]
    public async Task Relays_progress_only_for_repositories_the_user_administers()
    {
        var administered = await GivenReview(admin: true);
        var other = await GivenReview(admin: false);
        var factory = _github.CreateFactory(api);
        await using var connection = Connect(factory, await SignIn(factory));
        ConcurrentQueue<JsonElement> received = [];
        connection.On<JsonElement>("progress", received.Enqueue);
        await connection.StartAsync();

        Assert.True(await connection.InvokeAsync<bool>("Watch", administered.RepositoryId));
        Assert.False(await connection.InvokeAsync<bool>("Watch", other.RepositoryId));

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        while (!received.Any(e => e.GetProperty("reviewId").GetGuid() == administered.ReviewId))
        {
            await Report(other.ReviewId);
            await Report(administered.ReviewId);
            await Task.Delay(200, timeout.Token);
        }

        Assert.All(received, e => Assert.Equal(administered.ReviewId, e.GetProperty("reviewId").GetGuid()));
        var first = received.First();
        Assert.Equal(("running", 3, 7),
            (first.GetProperty("status").GetString(), first.GetProperty("chunksDone").GetInt32(),
                first.GetProperty("chunks").GetInt32()));
    }

    private async Task Report(Guid reviewId)
    {
        await using var scope = api.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IReviewProgress>()
            .Report(new ReviewProgress(reviewId, ReviewStatus.Running, 3, 7), CancellationToken.None);
    }

    private async Task<(long RepositoryId, Guid ReviewId)> GivenReview(bool admin)
    {
        var id = Random.Shared.NextInt64(1, long.MaxValue);
        var review = new Review(Guid.CreateVersion7(), id, "head");
        _github.ApiResponses[$"https://api.github.com/repositories/{id}"] = (HttpStatusCode.OK,
            JsonSerializer.Serialize(new { id, permissions = new { admin } }));

        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickPrDbContext>();
        db.Add(new Repository(id, "owner/repo", 1));
        db.Add(new PullRequest(id, id, 1, "Title"));
        db.Add(review);
        await db.SaveChangesAsync();

        return (id, review.Id);
    }

    private static async Task<string> SignIn(WebApplicationFactory<Program> factory)
    {
        var response = await FakeGitHub.SignIn(FakeGitHub.CreateClient(factory));

        return string.Join("; ", response.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';')[0]));
    }

    private static HubConnection Connect(WebApplicationFactory<Program> factory, string? cookie) =>
        new HubConnectionBuilder()
            .WithUrl("https://localhost/hubs/reviews", options =>
            {
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                if (cookie is not null)
                {
                    options.Headers["Cookie"] = cookie;
                }
            })
            .Build();
}
