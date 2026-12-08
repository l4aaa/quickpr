using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class GetInstallUrlTests(ApiFixture api)
{
    private const string App = "https://api.github.com/app";

    private readonly FakeGitHub _github = new();

    [Fact]
    public async Task Requires_sign_in()
    {
        var response = await _github.CreateClient(api).GetAsync("/api/app/install-url");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Reads_the_install_page_from_GitHub_once_as_the_app()
    {
        _github.ApiResponses[App] = (HttpStatusCode.OK, """{"html_url":"https://github.com/apps/quickpr-test"}""");
        var client = await SignedInClient();

        var first = await client.GetFromJsonAsync<JsonElement>("/api/app/install-url");
        var second = await client.GetFromJsonAsync<JsonElement>("/api/app/install-url");

        Assert.Equal("""{"url":"https://github.com/apps/quickpr-test/installations/new"}""", first.GetRawText());
        Assert.Equal(first.GetRawText(), second.GetRawText());
        Assert.Equal(1, _github.AppRequests);
    }

    [Fact]
    public async Task A_GitHub_failure_is_a_bad_gateway()
    {
        _github.ApiResponses[App] = (HttpStatusCode.InternalServerError, "{}");

        var response = await (await SignedInClient()).GetAsync("/api/app/install-url");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    private async Task<HttpClient> SignedInClient()
    {
        var client = _github.CreateClient(api);
        await FakeGitHub.SignIn(client);

        return client;
    }
}
