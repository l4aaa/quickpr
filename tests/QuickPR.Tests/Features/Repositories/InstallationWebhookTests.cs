using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuickPR.Domain.Repositories;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class InstallationWebhookTests(ApiFixture api)
{
    private readonly long _installation = Random.Shared.NextInt64(1, long.MaxValue);
    private readonly long _first = Random.Shared.NextInt64(1, long.MaxValue);
    private readonly long _second = Random.Shared.NextInt64(1, long.MaxValue);

    [Fact]
    public async Task A_new_installation_records_its_repositories()
    {
        var response = await Send("installation", new
        {
            action = "created",
            installation = new { id = _installation },
            repositories = new[] { Repo(_first, "owner/first"), Repo(_second, "owner/second") }
        });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(
            [new Repository(_first, "owner/first", _installation), new Repository(_second, "owner/second", _installation)],
            await Saved(_first, _second));
    }

    [Fact]
    public async Task Added_repositories_take_the_installation_they_were_added_to()
    {
        await GivenRepository(new Repository(_first, "owner/old-name", 1));

        var response = await Send("installation_repositories", new
        {
            action = "added",
            installation = new { id = _installation },
            repositories_added = new[] { Repo(_first, "owner/first") }
        });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal([new Repository(_first, "owner/first", _installation)], await Saved(_first));
    }

    [Theory]
    [InlineData("installation", "deleted")]
    [InlineData("installation_repositories", "removed")]
    [InlineData("installation", "suspend")]
    public async Task Removals_keep_the_recorded_repository(string eventName, string action)
    {
        var repository = new Repository(_first, "owner/first", _installation);
        await GivenRepository(repository);

        var response = await Send(eventName, new
        {
            action,
            installation = new { id = _installation },
            repositories_removed = new[] { Repo(_first, "owner/first") }
        });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal([repository], await Saved(_first));
    }

    [Theory]
    [InlineData("installation", """{"action":"created"}""")]
    [InlineData("installation_repositories", """{"action":"added","installation":{"id":1},"repositories_added":[{"id":1}]}""")]
    [InlineData("installation", "not json")]
    public async Task A_malformed_payload_is_a_bad_request(string eventName, string body)
    {
        var response = await Send(eventName, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static object Repo(long id, string fullName) => new { id, full_name = fullName };

    private Task<HttpResponseMessage> Send(string eventName, object payload) =>
        Send(eventName, JsonSerializer.Serialize(payload));

    private Task<HttpResponseMessage> Send(string eventName, string body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/webhooks/github")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Hub-Signature-256", ApiFixture.Sign(ApiFixture.Secret, body));
        request.Headers.Add("X-GitHub-Event", eventName);
        request.Headers.Add("X-GitHub-Delivery", Guid.NewGuid().ToString());

        return api.CreateClient().SendAsync(request);
    }

    private async Task GivenRepository(Repository repository)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickPrDbContext>();
        db.Add(repository);
        await db.SaveChangesAsync();
    }

    private async Task<Repository[]> Saved(params long[] ids)
    {
        await using var scope = api.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<QuickPrDbContext>().Repositories
            .Where(repository => ids.Contains(repository.Id))
            .OrderBy(repository => repository.FullName)
            .AsNoTracking()
            .ToArrayAsync();
    }
}
