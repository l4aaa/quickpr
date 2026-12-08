using QuickPR.Domain.Repositories;

namespace QuickPR.Application.Features.Repositories.Shared;

public interface IRepositorySettingsStore
{
    Task<RepositorySettings?> Find(long repositoryId, CancellationToken cancellationToken);

    void Add(RepositorySettings settings);

    Task Save(CancellationToken cancellationToken);
}
