using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Repositories.ListRepositories;
using QuickPR.Application.Reviews.FailReview;
using QuickPR.Application.Reviews.ProcessReview;
using QuickPR.Application.Reviews.ProcessReview.Fetching;
using QuickPR.Application.Reviews.QueueReview;
using QuickPR.Infrastructure.GitHub;
using QuickPR.Infrastructure.Messaging;
using QuickPR.Infrastructure.Persistence;
using QuickPR.Infrastructure.Repositories.ListRepositories;
using QuickPR.Infrastructure.Reviews.FailReview;
using QuickPR.Infrastructure.Reviews.ProcessReview;
using QuickPR.Infrastructure.Reviews.QueueReview;
using StackExchange.Redis;

namespace QuickPR.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        Func<string, string> connectionString) =>
        services
            .AddDbContext<QuickPrDbContext>(options => options.UseNpgsql(connectionString("Postgres")))
            .AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(connectionString("Redis")))
            .AddSingleton(_ => new RabbitMqConnection(connectionString("RabbitMq")))
            .AddKeyedSingleton<HttpMessageHandler>("GitHub",
                (_, _) => new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) })
            .AddSingleton<IInstalledRepositories, GitHubInstalledRepositories>()
            .AddScoped<IReviewStore, ReviewStore>()
            .AddScoped<IProcessReviewStore, ProcessReviewStore>()
            .AddScoped<IFailReviewStore, FailReviewStore>()
            .AddSingleton<IReviewLock, RedisReviewLock>()
            .AddSingleton<IReviewQueue, RabbitMqReviewQueue>();

    public static IServiceCollection AddGitHubApp(this IServiceCollection services, GitHubAppOptions options) =>
        services
            .AddSingleton(options)
            .AddSingleton(TimeProvider.System)
            .AddSingleton<GitHubAppToken>()
            .AddSingleton<GitHubInstallations>()
            .AddSingleton<IPullRequestSource, GitHubPullRequestSource>()
            .AddScoped<IReviewTargets, ReviewTargets>()
            .AddScoped<PullRequestFetcher>();

    public static async Task MigrateDatabase(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<QuickPrDbContext>().Database.MigrateAsync();
    }
}
