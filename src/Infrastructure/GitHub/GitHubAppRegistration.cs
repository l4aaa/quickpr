using Microsoft.Extensions.DependencyInjection;

namespace QuickPR.Infrastructure.GitHub;

public static class GitHubAppRegistration
{
    public static IServiceCollection AddGitHubApp(this IServiceCollection services, GitHubAppOptions options) =>
        services
            .AddSingleton(options)
            .AddSingleton(TimeProvider.System)
            .AddSingleton<GitHubAppToken>()
            .AddSingleton<GitHubInstallations>();
}
