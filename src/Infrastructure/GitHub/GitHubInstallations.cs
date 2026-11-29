using Microsoft.Extensions.DependencyInjection;
using Octokit;
using Octokit.Internal;
using StackExchange.Redis;

namespace QuickPR.Infrastructure.GitHub;

internal class GitHubInstallations(
    [FromKeyedServices("GitHub")] HttpMessageHandler gitHub,
    GitHubAppToken appToken,
    IConnectionMultiplexer redis)
{
    private static readonly TimeSpan ExpiryMargin = TimeSpan.FromMinutes(5);

    public async Task<T> Execute<T>(long installationId, Func<IGitHubClient, Task<T>> call, CancellationToken cancellationToken)
    {
        var client = CreateClient(new Credentials(await GetToken(installationId, cancellationToken)));
        try
        {
            return await call(client).WaitAsync(cancellationToken);
        }
        catch (AuthorizationException)
        {
            await redis.GetDatabase().KeyDeleteAsync(CacheKey(installationId));
            throw;
        }
    }

    private async Task<string> GetToken(long installationId, CancellationToken cancellationToken)
    {
        var cache = redis.GetDatabase();
        if ((string?)await cache.StringGetAsync(CacheKey(installationId)) is { } cached)
        {
            return cached;
        }

        var appClient = CreateClient(new Credentials(await appToken.Create(cancellationToken), AuthenticationType.Bearer));
        var token = await appClient.GitHubApps.CreateInstallationToken(installationId).WaitAsync(cancellationToken);

        var lifetime = token.ExpiresAt - DateTimeOffset.UtcNow - ExpiryMargin;
        if (lifetime > TimeSpan.Zero)
        {
            await cache.StringSetAsync(CacheKey(installationId), token.Token, lifetime);
        }

        return token.Token;
    }

    private GitHubClient CreateClient(Credentials credentials) =>
        new(new Connection(
            new ProductHeaderValue("QuickPR"),
            GitHubClient.GitHubApiUrl,
            new InMemoryCredentialStore(credentials),
            new HttpClientAdapter(() => new SharedHandler(gitHub)),
            new SimpleJsonSerializer()));

    private static string CacheKey(long installationId) => $"github-installation-token:{installationId}";

    private sealed class SharedHandler(HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        protected override void Dispose(bool disposing)
        {
        }
    }
}
