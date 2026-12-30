using Microsoft.Extensions.DependencyInjection;
using Octokit;
using Octokit.Internal;
using QuickPR.Application.Features.Reviews.Shared;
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
        if (await redis.GetDatabase().KeyExistsAsync(RateLimitKey(installationId)))
        {
            throw new GitHubRateLimitedException();
        }

        try
        {
            var token = await GetToken(installationId, cancellationToken);
            using var http = CreateHttp(cancellationToken);
            return await call(CreateClient(new Credentials(token), http));
        }
        catch (AuthorizationException)
        {
            await redis.GetDatabase().KeyDeleteAsync(CacheKey(installationId));
            throw;
        }
        catch (ApiException exception) when (GitHubRateLimit.WaitAfter(exception, DateTimeOffset.UtcNow) is { } wait)
        {
            await redis.GetDatabase().StringSetAsync(RateLimitKey(installationId), "limited", wait);
            throw new GitHubRateLimitedException(exception);
        }
    }

    private async Task<string> GetToken(long installationId, CancellationToken cancellationToken)
    {
        var cache = redis.GetDatabase();
        if ((string?)await cache.StringGetAsync(CacheKey(installationId)) is { } cached)
        {
            return cached;
        }

        var jwt = await appToken.Create(cancellationToken);
        using var http = CreateHttp(cancellationToken);
        var appClient = CreateClient(new Credentials(jwt, AuthenticationType.Bearer), http);
        var token = await appClient.GitHubApps.CreateInstallationToken(installationId);

        var lifetime = token.ExpiresAt - DateTimeOffset.UtcNow - ExpiryMargin;
        if (lifetime > TimeSpan.Zero)
        {
            await cache.StringSetAsync(CacheKey(installationId), token.Token, lifetime);
        }

        return token.Token;
    }

    private HttpClientAdapter CreateHttp(CancellationToken cancellationToken) =>
        new(() => new CallHandler(gitHub, cancellationToken));

    private static GitHubClient CreateClient(Credentials credentials, IHttpClient http) =>
        new(new Connection(
            new ProductHeaderValue("QuickPR"),
            GitHubClient.GitHubApiUrl,
            new InMemoryCredentialStore(credentials),
            http,
            new SimpleJsonSerializer()));

    private static string CacheKey(long installationId) => $"github-installation-token:{installationId}";

    private static string RateLimitKey(long installationId) => $"github-rate-limit:{installationId}";

    private sealed class CallHandler(HttpMessageHandler shared, CancellationToken callCancellation)
        : DelegatingHandler(shared)
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, callCancellation);
            return await base.SendAsync(request, linked.Token);
        }

        protected override void Dispose(bool disposing)
        {
        }
    }
}
