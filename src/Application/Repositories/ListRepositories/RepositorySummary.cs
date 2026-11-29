namespace QuickPR.Application.Repositories.ListRepositories;

public record RepositorySummary(long Id, string FullName, bool IsPrivate, string Url);
