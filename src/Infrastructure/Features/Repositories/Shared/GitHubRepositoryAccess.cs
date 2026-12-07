using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Repositories.Shared;
using QuickPR.Infrastructure.GitHub;

namespace QuickPR.Infrastructure.Features.Repositories.Shared;

internal class GitHubRepositoryAccess([FromKeyedServices("GitHub")] HttpMessageHandler gitHub) : IRepositoryAccess
{
    public async Task<bool> CanAdminister(
        string userAccessToken, long repositoryId, CancellationToken cancellationToken)
    {
        using var client = GitHubUserClient.Create(gitHub, userAccessToken);
        using var response = await client.GetAsync($"repositories/{repositoryId}", cancellationToken);
        switch (response.StatusCode)
        {
            case HttpStatusCode.Unauthorized:
                throw new UserAccessRejectedException();
            case HttpStatusCode.NotFound:
                return false;
        }

        response.EnsureSuccessStatusCode();
        var repository = await response.Content.ReadFromJsonAsync<RepositoryData>(GitHubUserClient.Json, cancellationToken);
        return repository!.Permissions?.Admin == true;
    }

    private record RepositoryData(Permissions? Permissions);

    private record Permissions(bool Admin);
}
