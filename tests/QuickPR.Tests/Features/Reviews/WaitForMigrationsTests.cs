using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using QuickPR.Infrastructure;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class WaitForMigrationsTests(ApiFixture api)
{
    [Fact]
    public async Task Waits_until_the_database_has_no_pending_migrations()
    {
        var connectionString = await EmptyDatabase();
        await using var services = new ServiceCollection()
            .AddDbContext<QuickPrDbContext>(options => options.UseNpgsql(connectionString))
            .BuildServiceProvider();

        var waiting = services.GetRequiredService<IServiceScopeFactory>()
            .WaitForMigrations(TimeSpan.FromMilliseconds(50), CancellationToken.None);
        await Task.Delay(TimeSpan.FromMilliseconds(500));
        Assert.False(waiting.IsCompleted);

        await services.MigrateDatabase();
        await waiting.WaitAsync(TimeSpan.FromSeconds(10));
    }

    private async Task<string> EmptyDatabase()
    {
        var connectionString = new NpgsqlConnectionStringBuilder(api.ConnectionString("Postgres"));
        var name = $"empty_{Guid.NewGuid():N}";
        await using (var connection = new NpgsqlConnection(connectionString.ConnectionString))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE {name}", connection);
            await command.ExecuteNonQueryAsync();
        }

        connectionString.Database = name;
        return connectionString.ConnectionString;
    }
}
