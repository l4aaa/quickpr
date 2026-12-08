using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Repositories.ListRepositories;
using QuickPR.Application.Features.Repositories.Shared;
using QuickPR.Infrastructure.GitHub;

namespace QuickPR.Infrastructure.Features.Repositories.ListRepositories;

internal class GitHubInstalledRepositories([FromKeyedServices("GitHub")] HttpMessageHandler gitHub)
    : IInstalledRepositories
{
    private const int PageSize = 100;

    public async Task<IReadOnlyList<Installation>> List(
        string userAccessToken, CancellationToken cancellationToken)
    {
        using var client = GitHubUserClient.Create(gitHub, userAccessToken);

        var installations = await GetAllPages<InstallationsPage, InstallationData>(
            client, "user/installations", page => page.Installations, cancellationToken);

        List<Installation> result = [];
        foreach (var installation in installations)
        {
            var installed = await GetAllPages<RepositoriesPage, RepositoryData>(
                client, $"user/installations/{installation.Id}/repositories", page => page.Repositories,
                cancellationToken);
            result.Add(new Installation(installation.Id, installation.Account.Login, installation.HtmlUrl,
            [
                .. installed.Select(repository => new InstalledRepository(
                    repository.Id, repository.FullName, repository.IsPrivate, repository.HtmlUrl,
                    repository.Permissions.Admin))
            ]));
        }

        return result;
    }

    private static async Task<List<TItem>> GetAllPages<TPage, TItem>(
        HttpClient client, string path, Func<TPage, IReadOnlyList<TItem>> items, CancellationToken cancellationToken)
    {
        List<TItem> all = [];
        for (var page = 1; ; page++)
        {
            using var response = await client.GetAsync($"{path}?per_page={PageSize}&page={page}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                throw new UserAccessRejectedException();
            }

            response.EnsureSuccessStatusCode();
            var pageItems = items((await response.Content.ReadFromJsonAsync<TPage>(GitHubUserClient.Json, cancellationToken))!);
            all.AddRange(pageItems);

            if (pageItems.Count < PageSize)
            {
                return all;
            }
        }
    }

    private record InstallationsPage(IReadOnlyList<InstallationData> Installations);

    private record InstallationData(long Id, Account Account, string HtmlUrl);

    private record Account(string Login);

    private record RepositoriesPage(IReadOnlyList<RepositoryData> Repositories);

    private record RepositoryData(
        long Id,
        string FullName,
        [property: JsonPropertyName("private")] bool IsPrivate,
        string HtmlUrl,
        Permissions Permissions);

    private record Permissions(bool Admin);
}
