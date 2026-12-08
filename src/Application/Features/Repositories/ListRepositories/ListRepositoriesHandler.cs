namespace QuickPR.Application.Features.Repositories.ListRepositories;

public class ListRepositoriesHandler(IInstalledRepositories installedRepositories)
{
    public async Task<IReadOnlyList<InstallationSummary>> Handle(
        ListRepositoriesQuery query, CancellationToken cancellationToken)
    {
        var installations = await installedRepositories.List(query.UserAccessToken, cancellationToken);

        return
        [
            .. installations
                .Select(installation => new InstallationSummary(
                    installation.Id, installation.Account, installation.ManageUrl, Administered(installation)))
                .Where(installation => installation.Repositories.Count > 0)
                .OrderBy(installation => installation.Account, StringComparer.OrdinalIgnoreCase)
        ];
    }

    private static RepositorySummary[] Administered(Installation installation) =>
    [
        .. installation.Repositories
            .Where(repository => repository.CanAdminister)
            .OrderBy(repository => repository.FullName, StringComparer.OrdinalIgnoreCase)
            .Select(repository => new RepositorySummary(
                repository.Id, repository.FullName, repository.IsPrivate, repository.Url))
    ];
}
