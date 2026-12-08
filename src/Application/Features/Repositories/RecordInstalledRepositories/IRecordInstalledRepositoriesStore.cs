using QuickPR.Domain.Repositories;

namespace QuickPR.Application.Features.Repositories.RecordInstalledRepositories;

public interface IRecordInstalledRepositoriesStore
{
    Task Save(Repository repository, CancellationToken cancellationToken);
}
