using System.Net;
using System.Text;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class HttpContractTests(ApiFixture api)
{
    [Theory]
    [InlineData("GET", "/api/auth/me", HttpStatusCode.Unauthorized)]
    [InlineData("GET", "/api/repositories", HttpStatusCode.Unauthorized)]
    [InlineData("GET", "/api/app/install-url", HttpStatusCode.Unauthorized)]
    [InlineData("POST", "/api/auth/logout", HttpStatusCode.NoContent)]
    [InlineData("GET", "/api/auth/logout", HttpStatusCode.MethodNotAllowed)]
    [InlineData("POST", "/api/auth/login", HttpStatusCode.MethodNotAllowed)]
    [InlineData("GET", "/webhooks/github", HttpStatusCode.MethodNotAllowed)]
    [InlineData("POST", "/webhooks/github", HttpStatusCode.Unauthorized)]
    public async Task Routes_answer_with_an_empty_body(string method, string path, HttpStatusCode expected)
    {
        var response = await new FakeGitHub().CreateClient(api)
            .SendAsync(new HttpRequestMessage(new HttpMethod(method), path));

        Assert.Equal(expected, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("ping", "{}", "application/json", HttpStatusCode.Accepted)]
    [InlineData("pull_request", "{}", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("ping", "payload=%7B%7D", "application/x-www-form-urlencoded", HttpStatusCode.Accepted)]
    public async Task Signed_webhooks_are_verified_on_the_raw_body(
        string eventName, string body, string contentType, HttpStatusCode expected)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/webhooks/github")
        {
            Content = new StringContent(body, Encoding.UTF8, contentType)
        };
        request.Headers.Add("X-GitHub-Event", eventName);
        request.Headers.Add("X-GitHub-Delivery", Guid.NewGuid().ToString());
        request.Headers.Add("X-Hub-Signature-256", ApiFixture.Sign(ApiFixture.Secret, body));

        var response = await api.CreateClient().SendAsync(request);

        Assert.Equal(expected, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
    }
}
