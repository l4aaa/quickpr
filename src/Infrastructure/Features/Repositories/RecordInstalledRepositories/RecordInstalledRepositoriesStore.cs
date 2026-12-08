using QuickPR.Application.Features.Repositories.RecordInstalledRepositories;
using QuickPR.Domain.Repositories;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Features.Repositories.RecordInstalledRepositories;

internal class RecordInstalledRepositoriesStore(QuickPrDbContext db) : IRecordInstalledRepositoriesStore
{
    public Task Save(Repository repository, CancellationToken cancellationToken) =>
        db.Database.UpsertRepository(repository, cancellationToken);
}
