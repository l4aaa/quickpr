using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using QuickPR.Domain.Repositories;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class RepositorySettingsTests(ApiFixture api)
{
    private const string Defaults = """{"strictness":"normal","ignoredPaths":[],"customInstructions":null}""";

    private readonly long _id = Random.Shared.NextInt64(1, long.MaxValue);
    private readonly FakeGitHub _github = new();

    private string Settings => $"/api/repositories/{_id}/settings";

    [Fact]
    public async Task Requires_sign_in()
    {
        var client = _github.CreateClient(api);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Settings)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Put(client, Valid())).StatusCode);
    }

    [Fact]
    public async Task Starts_with_the_defaults()
    {
        GivenAdmin(true);

        var settings = await (await SignedInClient()).GetFromJsonAsync<JsonElement>(Settings);

        Assert.Equal(Defaults, settings.GetRawText());
    }

    [Fact]
    public async Task Saves_cleaned_settings()
    {
        GivenAdmin(true);
        var client = await SignedInClient();

        var response = await Put(client, new
        {
            strictness = "strict",
            ignoredPaths = new[] { " **/*.lock ", "", "docs/**", "**/*.lock" },
            customInstructions = "  Focus on SQL injection.  "
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(
            """{"strictness":"strict","ignoredPaths":["**/*.lock","docs/**"],"customInstructions":"Focus on SQL injection."}""",
            (await client.GetFromJsonAsync<JsonElement>(Settings)).GetRawText());

        await Put(client, new { strictness = "relaxed", ignoredPaths = Array.Empty<string>(), customInstructions = " " });
        Assert.Equal(
            """{"strictness":"relaxed","ignoredPaths":[],"customInstructions":null}""",
            (await client.GetFromJsonAsync<JsonElement>(Settings)).GetRawText());
    }

    [Theory]
    [InlineData(false, HttpStatusCode.OK)]
    [InlineData(null, HttpStatusCode.NotFound)]
    public async Task Is_forbidden_without_admin_rights(bool? admin, HttpStatusCode gitHubStatus)
    {
        _github.ApiResponses[Repository] = (gitHubStatus,
            admin is null ? "{}" : JsonSerializer.Serialize(new { id = _id, permissions = new { admin } }));
        var client = await SignedInClient();

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Settings)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Put(client, Valid())).StatusCode);
        GivenAdmin(true);
        Assert.Equal(Defaults, (await client.GetFromJsonAsync<JsonElement>(Settings)).GetRawText());
    }

    public static TheoryData<string> InvalidBodies => new()
    {
        """{"strictness":"loud","ignoredPaths":[],"customInstructions":null}""",
        """{"strictness":2,"ignoredPaths":[],"customInstructions":null}""",
        """{"strictness":"strict","customInstructions":null}""",
        """{"strictness":"strict","ignoredPaths":null,"customInstructions":null}""",
        $$"""{"strictness":"strict","ignoredPaths":[{{string.Join(',', Enumerable.Range(0, RepositorySettings.MaxIgnoredPaths + 1).Select(n => $"\"{n}/**\""))}}],"customInstructions":null}""",
        $$"""{"strictness":"strict","ignoredPaths":["{{new string('a', RepositorySettings.MaxPatternCharacters + 1)}}"],"customInstructions":null}""",
        """{"strictness":"strict","ignoredPaths":["a\nb"],"customInstructions":null}""",
        $$"""{"strictness":"strict","ignoredPaths":[],"customInstructions":"{{new string('a', RepositorySettings.MaxCustomInstructionsCharacters + 1)}}"}""",
        "not json"
    };

    [Theory]
    [MemberData(nameof(InvalidBodies))]
    public async Task Rejects_invalid_settings_and_keeps_the_saved_ones(string body)
    {
        GivenAdmin(true);
        var client = await SignedInClient();

        var response = await client.PutAsync(Settings, new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(Defaults, (await client.GetFromJsonAsync<JsonElement>(Settings)).GetRawText());
    }

    [Fact]
    public async Task A_token_GitHub_rejects_ends_the_session()
    {
        _github.ApiResponses[Repository] = (HttpStatusCode.Unauthorized, "{}");
        var client = await SignedInClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Settings)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Other_GitHub_failures_are_a_bad_gateway()
    {
        _github.ApiResponses[Repository] = (HttpStatusCode.Forbidden, "{}");
        var client = await SignedInClient();

        Assert.Equal(HttpStatusCode.BadGateway, (await client.GetAsync(Settings)).StatusCode);
        Assert.Equal(HttpStatusCode.BadGateway, (await Put(client, Valid())).StatusCode);
    }

    private string Repository => $"https://api.github.com/repositories/{_id}";

    private void GivenAdmin(bool admin) =>
        _github.ApiResponses[Repository] = (HttpStatusCode.OK,
            JsonSerializer.Serialize(new { id = _id, permissions = new { admin } }));

    private async Task<HttpClient> SignedInClient()
    {
        var client = _github.CreateClient(api);
        await FakeGitHub.SignIn(client);

        return client;
    }

    private Task<HttpResponseMessage> Put(HttpClient client, object body) => client.PutAsJsonAsync(Settings, body);

    private static object Valid() =>
        new { strictness = "strict", ignoredPaths = Array.Empty<string>(), customInstructions = (string?)null };
}
