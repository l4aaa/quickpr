using QuickPR.Domain.Repositories;

namespace QuickPR.Application.Features.Repositories.RecordInstalledRepositories;

public record RecordInstalledRepositoriesCommand(IReadOnlyList<Repository> Repositories);
