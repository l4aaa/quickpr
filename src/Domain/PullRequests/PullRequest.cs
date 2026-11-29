namespace QuickPR.Domain.PullRequests;

public record PullRequest(long Id, long RepositoryId, int Number, string Title);
