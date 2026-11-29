using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Features.Repositories.ListRepositories;

namespace QuickPR.Infrastructure.Features.Repositories.ListRepositories;

internal class GitHubInstalledRepositories([FromKeyedServices("GitHub")] HttpMessageHandler gitHub)
    : IInstalledRepositories
{
    private const int PageSize = 100;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    public async Task<IReadOnlyList<InstalledRepository>> List(
        string userAccessToken, CancellationToken cancellationToken)
    {
        using var client = CreateClient(userAccessToken);

        var installations = await GetAllPages<InstallationsPage, Installation>(
            client, "user/installations", page => page.Installations, cancellationToken);

        List<InstalledRepository> repositories = [];
        foreach (var installation in installations)
        {
            var installed = await GetAllPages<RepositoriesPage, RepositoryData>(
                client, $"user/installations/{installation.Id}/repositories", page => page.Repositories,
                cancellationToken);
            repositories.AddRange(installed.Select(repository => new InstalledRepository(
                repository.Id, repository.FullName, repository.IsPrivate, repository.HtmlUrl,
                repository.Permissions.Admin)));
        }

        return repositories;
    }

    private HttpClient CreateClient(string userAccessToken)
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
            var pageItems = items((await response.Content.ReadFromJsonAsync<TPage>(Json, cancellationToken))!);
            all.AddRange(pageItems);

            if (pageItems.Count < PageSize)
            {
                return all;
            }
        }
    }

    private record InstallationsPage(IReadOnlyList<Installation> Installations);

    private record Installation(long Id);

    private record RepositoriesPage(IReadOnlyList<RepositoryData> Repositories);

    private record RepositoryData(
        long Id,
        string FullName,
        [property: JsonPropertyName("private")] bool IsPrivate,
        string HtmlUrl,
        Permissions Permissions);

    private record Permissions(bool Admin);
}
