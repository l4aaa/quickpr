namespace QuickPR.Application.Features.Repositories.ListRepositories;

public class ListRepositoriesHandler(IInstalledRepositories installedRepositories)
{
    public async Task<IReadOnlyList<RepositorySummary>> Handle(
        ListRepositoriesQuery query, CancellationToken cancellationToken)
    {
        var repositories = await installedRepositories.List(query.UserAccessToken, cancellationToken);

        return
        [
            .. repositories
                .Where(repository => repository.CanAdminister)
                .OrderBy(repository => repository.FullName, StringComparer.OrdinalIgnoreCase)
                .Select(repository => new RepositorySummary(
                    repository.Id, repository.FullName, repository.IsPrivate, repository.Url))
        ];
    }
}
