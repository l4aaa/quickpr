using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;

namespace QuickPR.Tests;

public class WebhookTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Secret = "test-secret";
    private const string Payload = """{"action":"opened","title":"Ünïcode ✓"}""";

    [Fact]
    public async Task Valid_signature_is_accepted()
    {
        var response = await Send(Secret, Payload, Sign(Secret, Payload));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("sha256=00")]
    [InlineData("garbage")]
    public async Task Missing_or_malformed_signature_is_rejected(string? signature)
    {
        var response = await Send(Secret, Payload, signature);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Tampered_body_is_rejected()
    {
        var response = await Send(Secret, Payload + " ", Sign(Secret, Payload));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Unconfigured_secret_rejects_even_a_matching_signature()
    {
        var response = await Send("", Payload, Sign("", Payload));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    private Task<HttpResponseMessage> Send(string configuredSecret, string body, string? signature)
    {
        var client = factory
            .WithWebHostBuilder(builder => builder.UseSetting("GitHub:WebhookSecret", configuredSecret))
            .CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Post, "/webhooks/github")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        if (signature is not null)
        {
            request.Headers.Add("X-Hub-Signature-256", signature);
        }

        return client.SendAsync(request);
    }

    private static string Sign(string secret, string body) =>
        "sha256=" + Convert.ToHexStringLower(
            HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body)));
}
