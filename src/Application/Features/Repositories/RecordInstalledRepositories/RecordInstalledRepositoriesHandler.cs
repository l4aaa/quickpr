namespace QuickPR.Application.Features.Repositories.RecordInstalledRepositories;

public class RecordInstalledRepositoriesHandler(IRecordInstalledRepositoriesStore store)
{
    public async Task Handle(RecordInstalledRepositoriesCommand command, CancellationToken cancellationToken)
    {
        foreach (var repository in command.Repositories)
        {
            await store.Save(repository, cancellationToken);
        }
    }
}
