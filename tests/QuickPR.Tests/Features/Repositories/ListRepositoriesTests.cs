using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class ListRepositoriesTests(ApiFixture api)
{
    private const string Installations = "https://api.github.com/user/installations?per_page=100&page=";

    private readonly FakeGitHub _github = new();

    [Fact]
    public async Task Requires_sign_in()
    {
        var response = await _github.CreateClient(api).GetAsync("/api/repositories");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Lists_only_administered_repositories_across_installations_and_pages()
    {
        GivenInstallations(1, 2);
        GivenRepositories(1, page: 1, Enumerable.Range(1, 100).Select(id => Repository(id, $"owner/other-{id}", admin: false)));
        GivenRepositories(1, page: 2, [Repository(101, "owner/zebra", admin: true)]);
        GivenRepositories(2, page: 1, [Repository(102, "Owner/apple", admin: true, isPrivate: true)]);

        var repositories = await (await SignedInClient()).GetFromJsonAsync<JsonElement>("/api/repositories");

        Assert.Equal(
            """[{"id":102,"fullName":"Owner/apple","isPrivate":true,"url":"https://github.com/Owner/apple"},{"id":101,"fullName":"owner/zebra","isPrivate":false,"url":"https://github.com/owner/zebra"}]""",
            repositories.GetRawText());
    }

    [Fact]
    public async Task Is_empty_without_installations()
    {
        GivenInstallations();

        var repositories = await (await SignedInClient()).GetFromJsonAsync<JsonElement>("/api/repositories");

        Assert.Equal("[]", repositories.GetRawText());
    }

    [Fact]
    public async Task A_token_GitHub_rejects_ends_the_session()
    {
        _github.ApiResponses[Installations + 1] = (HttpStatusCode.Unauthorized, "{}");
        var client = await SignedInClient();

        var response = await client.GetAsync("/api/repositories");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Other_GitHub_failures_are_a_bad_gateway_and_keep_the_session(HttpStatusCode status)
    {
        _github.ApiResponses[Installations + 1] = (status, "{}");
        var client = await SignedInClient();

        var response = await client.GetAsync("/api/repositories");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    private async Task<HttpClient> SignedInClient()
    {
        var client = _github.CreateClient(api);
        await FakeGitHub.SignIn(client);

        return client;
    }

    private void GivenInstallations(params int[] ids) =>
        _github.ApiResponses[Installations + 1] = (HttpStatusCode.OK,
            JsonSerializer.Serialize(new { installations = ids.Select(id => new { id }) }));

    private void GivenRepositories(int installation, int page, IEnumerable<object> repositories) =>
        _github.ApiResponses[$"https://api.github.com/user/installations/{installation}/repositories?per_page=100&page={page}"] =
            (HttpStatusCode.OK, JsonSerializer.Serialize(new { repositories }));

    private static object Repository(int id, string name, bool admin, bool isPrivate = false) => new
    {
        id,
        full_name = name,
        @private = isPrivate,
        html_url = $"https://github.com/{name}",
        permissions = new { admin }
    };
}
