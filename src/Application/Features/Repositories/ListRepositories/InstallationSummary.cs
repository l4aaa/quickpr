namespace QuickPR.Application.Features.Repositories.ListRepositories;

public record InstallationSummary(long Id, string Account, string ManageUrl, IReadOnlyList<RepositorySummary> Repositories);

public record RepositorySummary(long Id, string FullName, bool IsPrivate, string Url);
