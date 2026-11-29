using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Testcontainers.Redis;

namespace QuickPR.Tests;

public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Secret = "test-secret";
    public const string ClientId = "test-client-id";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("pgvector/pgvector:pg19").Build();
    private readonly RedisContainer _redis = new RedisBuilder("redis:8.10").Build();
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4.4-management").Build();

    public string RabbitMqConnectionString => _rabbitMq.GetConnectionString();

    public string ConnectionString(string name) => name switch
    {
        "Postgres" => _postgres.GetConnectionString(),
        "Redis" => _redis.GetConnectionString(),
        _ => RabbitMqConnectionString
    };

    public Task InitializeAsync() =>
        Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync(), _rabbitMq.StartAsync());

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await Task.WhenAll(
            _postgres.DisposeAsync().AsTask(), _redis.DisposeAsync().AsTask(), _rabbitMq.DisposeAsync().AsTask());
    }

    public static string Sign(string secret, string body) =>
        "sha256=" + Convert.ToHexStringLower(
            HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body)));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Postgres", _postgres.GetConnectionString());
        builder.UseSetting("ConnectionStrings:Redis", _redis.GetConnectionString());
        builder.UseSetting("ConnectionStrings:RabbitMq", _rabbitMq.GetConnectionString());
        builder.UseSetting("GitHub:WebhookSecret", Secret);
        builder.UseSetting("GitHub:ClientId", ClientId);
        builder.UseSetting("GitHub:ClientSecret", "test-client-secret");
    }
}

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}
