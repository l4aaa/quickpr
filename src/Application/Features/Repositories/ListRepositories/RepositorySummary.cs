namespace QuickPR.Application.Features.Repositories.ListRepositories;

public record RepositorySummary(long Id, string FullName, bool IsPrivate, string Url);
