using System.Net;
using System.Text;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

namespace QuickPR.Tests;

public class FakeGitHub : HttpMessageHandler
{
    public const string AccessToken = "user-access-token";

    public Dictionary<string, (HttpStatusCode Status, string Json)> ApiResponses { get; } = [];

    public WebApplicationFactory<Program> CreateFactory(ApiFixture api) =>
        api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.PostConfigure<OAuthOptions>("GitHub", options => options.Backchannel = new HttpClient(this));
            services.AddKeyedSingleton<HttpMessageHandler>("GitHub", this);
        }));

    public HttpClient CreateClient(ApiFixture api, string baseAddress = "https://localhost") =>
        CreateClient(CreateFactory(api), baseAddress);

    public static HttpClient CreateClient(WebApplicationFactory<Program> factory, string baseAddress = "https://localhost") =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri(baseAddress),
                AllowAutoRedirect = false
            });

    public static async Task<string> StartSignIn(HttpClient client)
    {
        var login = await client.GetAsync("/api/auth/login");

        return Uri.EscapeDataString(QueryHelpers.ParseQuery(login.Headers.Location!.Query)["state"].ToString());
    }

    public static async Task<HttpResponseMessage> SignIn(HttpClient client)
    {
        var state = await StartSignIn(client);

        return await client.GetAsync($"/api/auth/callback?code=code&state={state}");
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.AbsoluteUri;
        if (url == "https://github.com/login/oauth/access_token")
        {
            return Respond(HttpStatusCode.OK,
                $$"""{"access_token":"{{AccessToken}}","token_type":"bearer","expires_in":3600}""");
        }

        if (request.Headers.Authorization?.Parameter != AccessToken || request.Headers.UserAgent.Count == 0)
        {
            return Respond(HttpStatusCode.Forbidden, "{}");
        }

        if (url == "https://api.github.com/user")
        {
            return Respond(HttpStatusCode.OK, """{"id":42,"login":"octocat"}""");
        }

        return ApiResponses.TryGetValue(url, out var response)
            ? Respond(response.Status, response.Json)
            : Respond(HttpStatusCode.NotFound, "{}");
    }

    private static Task<HttpResponseMessage> Respond(HttpStatusCode status, string json) =>
        Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
}
