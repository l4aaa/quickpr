namespace QuickPR.Application.Features.Repositories.Shared;

public interface IRepositoryAccess
{
    Task<bool> CanAdminister(string userAccessToken, long repositoryId, CancellationToken cancellationToken);
}
