using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Repositories.GetInstallUrl;
using QuickPR.Infrastructure.GitHub;

namespace QuickPR.Infrastructure.Features.Repositories.GetInstallUrl;

internal class GitHubAppInstallUrl(
    [FromKeyedServices("GitHub")] HttpMessageHandler gitHub,
    GitHubAppToken appToken) : IAppInstallUrl
{
    private string? _url;

    public async Task<string> Get(CancellationToken cancellationToken)
    {
        if (_url is null)
        {
            using var client = GitHubUserClient.Create(gitHub, await appToken.Create(cancellationToken));
            var app = await client.GetFromJsonAsync<App>("app", GitHubUserClient.Json, cancellationToken);
            _url = $"{app!.HtmlUrl}/installations/new";
        }

        return _url;
    }

    private record App(string HtmlUrl);
}
