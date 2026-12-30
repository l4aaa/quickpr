namespace QuickPR.Application.Features.Reviews.Shared;

public class GitHubRateLimitedException(Exception? inner = null)
    : Exception("GitHub is limiting requests for this installation", inner);
