using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuickPR.Infrastructure.Messaging;
using QuickPR.Infrastructure.Persistence;
using StackExchange.Redis;

namespace QuickPR.Infrastructure;

public static class InfrastructureRegistration
{
    public static IServiceCollection AddSharedInfrastructure(
        this IServiceCollection services,
        Func<string, string> connectionString) =>
        services
            .AddDbContext<QuickPrDbContext>(options => options.UseNpgsql(connectionString("Postgres")))
            .AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(connectionString("Redis")))
            .AddSingleton(_ => new RabbitMqConnection(connectionString("RabbitMq")))
            .AddKeyedSingleton<HttpMessageHandler>("GitHub",
                (_, _) => new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) });

    public static async Task MigrateDatabase(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<QuickPrDbContext>().Database.MigrateAsync();
    }
}
