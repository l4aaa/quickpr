using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class SignInTests(ApiFixture api)
{
    [Fact]
    public async Task Current_user_requires_sign_in()
    {
        var response = await CreateClient().GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_redirects_to_GitHub_with_a_callback_on_the_requested_host()
    {
        var response = await CreateClient("http://localhost:8080").GetAsync("/api/auth/login");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!;
        Assert.Equal("https://github.com/login/oauth/authorize", location.GetLeftPart(UriPartial.Path));
        var query = QueryHelpers.ParseQuery(location.Query);
        Assert.Equal(ApiFixture.ClientId, query["client_id"]);
        Assert.Equal("http://localhost:8080/api/auth/callback", query["redirect_uri"]);
        Assert.Equal("S256", query["code_challenge_method"]);
        Assert.NotEmpty(query["state"].ToString());
    }

    [Fact]
    public async Task Signing_in_sets_a_protected_cookie_that_identifies_the_user()
    {
        var client = CreateClient();

        var callback = await FakeGitHub.SignIn(client);

        Assert.Equal("/", callback.Headers.Location?.OriginalString);
        var cookie = Assert.Single(SetCookies(callback), c => c.StartsWith("quickpr-session="));
        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=lax", cookie);
        Assert.DoesNotContain(FakeGitHub.AccessToken, cookie);
        var expires = DateTimeOffset.Parse(cookie.Split("expires=")[1].Split(';')[0]);
        Assert.InRange(expires - DateTimeOffset.UtcNow, TimeSpan.FromMinutes(55), TimeSpan.FromMinutes(61));

        var me = await client.GetFromJsonAsync<Dictionary<string, object>>("/api/auth/me");
        Assert.Equal(["id", "login"], me!.Keys.Order());
        Assert.Equal("42", me["id"].ToString());
        Assert.Equal("octocat", me["login"].ToString());
    }

    [Fact]
    public async Task Callback_without_state_restarts_sign_in()
    {
        var response = await CreateClient().GetAsync("/api/auth/callback?code=code&installation_id=1");

        Assert.Equal("/api/auth/login", response.Headers.Location?.OriginalString);
        Assert.DoesNotContain(SetCookies(response), c => c.StartsWith("quickpr-session="));
    }

    [Theory]
    [InlineData("code=code&state=forged")]
    [InlineData("error=access_denied&state=forged")]
    public async Task Failed_sign_in_returns_to_the_dashboard_without_a_session(string query)
    {
        var response = await CreateClient().GetAsync($"/api/auth/callback?{query}");

        Assert.Equal("/?signIn=failed", response.Headers.Location?.OriginalString);
        Assert.DoesNotContain(SetCookies(response), c => c.StartsWith("quickpr-session="));
    }

    [Fact]
    public async Task Cancelling_on_GitHub_returns_to_the_dashboard_without_a_session()
    {
        var client = CreateClient();
        var state = await FakeGitHub.StartSignIn(client);

        var response = await client.GetAsync($"/api/auth/callback?error=access_denied&state={state}");

        Assert.Equal("/?signIn=failed", response.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Sign_out_ends_the_session()
    {
        var client = CreateClient();
        await FakeGitHub.SignIn(client);

        var response = await client.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    private HttpClient CreateClient(string baseAddress = "https://localhost") =>
        new FakeGitHub().CreateClient(api, baseAddress);

    private static IEnumerable<string> SetCookies(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies : [];
}
