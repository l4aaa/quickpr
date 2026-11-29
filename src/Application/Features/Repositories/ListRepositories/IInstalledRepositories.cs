namespace QuickPR.Application.Features.Repositories.ListRepositories;

public interface IInstalledRepositories
{
    Task<IReadOnlyList<InstalledRepository>> List(string userAccessToken, CancellationToken cancellationToken);
}

public record InstalledRepository(long Id, string FullName, bool IsPrivate, string Url, bool CanAdminister);
