using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuickPR.Application.Repositories.ListRepositories;
using QuickPR.Application.Reviews.QueueReview;
using QuickPR.Infrastructure.Messaging;
using QuickPR.Infrastructure.Persistence;
using QuickPR.Infrastructure.Repositories.ListRepositories;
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
            .AddSingleton<IReviewLock, RedisReviewLock>()
            .AddSingleton<IReviewQueue, RabbitMqReviewQueue>();

    public static async Task MigrateDatabase(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<QuickPrDbContext>().Database.MigrateAsync();
    }
}
