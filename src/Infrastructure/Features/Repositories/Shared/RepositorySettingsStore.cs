using QuickPR.Application.Features.Repositories.Shared;
using QuickPR.Domain.Repositories;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Features.Repositories.Shared;

internal class RepositorySettingsStore(QuickPrDbContext db) : IRepositorySettingsStore
{
    public async Task<RepositorySettings?> Find(long repositoryId, CancellationToken cancellationToken) =>
        await db.RepositorySettings.FindAsync([repositoryId], cancellationToken);

    public void Add(RepositorySettings settings) => db.RepositorySettings.Add(settings);

    public Task Save(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
