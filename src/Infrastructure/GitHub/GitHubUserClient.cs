using System.Net.Http.Headers;
using System.Text.Json;

namespace QuickPR.Infrastructure.GitHub;

internal static class GitHubUserClient
{
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    public static HttpClient Create(HttpMessageHandler gitHub, string userAccessToken)
    {
        var client = new HttpClient(gitHub, disposeHandler: false)
        {
            BaseAddress = new Uri("https://api.github.com/"),
            Timeout = TimeSpan.FromSeconds(10)
        };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", userAccessToken);
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("QuickPR", null));
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

        return client;
    }
}
