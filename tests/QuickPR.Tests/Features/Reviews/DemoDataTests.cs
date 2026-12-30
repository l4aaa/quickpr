using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class DemoDataTests(ApiFixture api)
{
    private readonly long _id = Random.Shared.NextInt64(1, long.MaxValue);
    private readonly FakeGitHub _github = new();

    [Fact]
    public async Task Fills_the_pages_of_a_repository_and_can_run_again()
    {
        _github.ApiResponses[$"https://api.github.com/repositories/{_id}"] = (HttpStatusCode.OK,
            JsonSerializer.Serialize(new { id = _id, permissions = new { admin = true } }));
        var client = _github.CreateClient(api);
        await FakeGitHub.SignIn(client);

        await RunScript();
        await RunScript();

        var reviews = await client.GetFromJsonAsync<JsonElement[]>($"/api/repositories/{_id}/reviews");
        Assert.Equal(["completed", "failed", "skipped"],
            reviews!.Select(review => review.GetProperty("status").GetString()).Distinct().Order());
        var completed = reviews!.First(review => review.GetProperty("findings").GetInt32() > 0);
        var details = await client.GetFromJsonAsync<JsonElement>(
            $"/api/repositories/{_id}/reviews/{completed.GetProperty("id").GetGuid()}");
        Assert.NotEmpty(details.GetProperty("findings").EnumerateArray());

        var statistics = await client.GetFromJsonAsync<JsonElement>($"/api/repositories/{_id}/statistics");
        var weeks = statistics.GetProperty("weeks").EnumerateArray().ToArray();
        Assert.Equal(60, Sum(weeks, "completed") + Sum(weeks, "skipped") + Sum(weeks, "failed"));
        Assert.True(NotHelpfulShare(weeks[..6]) > NotHelpfulShare(weeks[6..]) + 0.1);

        var settings = await client.GetFromJsonAsync<JsonElement>($"/api/repositories/{_id}/settings");
        Assert.Equal("strict", settings.GetProperty("strictness").GetString());
    }

    private async Task RunScript()
    {
        var script = (await File.ReadAllTextAsync("demo.sql"))
            .Replace(":repository_id", _id.ToString())
            .Replace(":'repository'", "'owner/repo'");
        await using var connection = new NpgsqlConnection(api.ConnectionString("Postgres"));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(script, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static int Sum(IEnumerable<JsonElement> weeks, string count) =>
        weeks.Sum(week => week.GetProperty(count).GetInt32());

    private static double NotHelpfulShare(JsonElement[] weeks) =>
        (double)Sum(weeks, "notHelpful") / (Sum(weeks, "helpful") + Sum(weeks, "notHelpful"));
}
