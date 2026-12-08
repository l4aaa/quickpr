namespace QuickPR.Application.Features.Repositories.ListRepositories;

public interface IInstalledRepositories
{
    Task<IReadOnlyList<Installation>> List(string userAccessToken, CancellationToken cancellationToken);
}

public record Installation(long Id, string Account, string ManageUrl, IReadOnlyList<InstalledRepository> Repositories);

public record InstalledRepository(long Id, string FullName, bool IsPrivate, string Url, bool CanAdminister);
