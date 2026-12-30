using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using QuickPR.Application.Features.Reviews.ProcessReview;
using QuickPR.Worker.Features.Reviews.ProcessReview;
using QuickPR.Worker.Features.Reviews.RequeuePendingReviews;

namespace QuickPR.Tests;

public class ReviewWorkerTests
{
    private static readonly Dictionary<string, string?> Settings = new()
    {
        ["ConnectionStrings:Postgres"] = "Host=postgres.test",
        ["ConnectionStrings:Redis"] = "redis.test",
        ["ConnectionStrings:RabbitMq"] = "amqp://rabbitmq.test",
        ["GitHub:AppId"] = "1",
        ["GitHub:PrivateKeyPath"] = "/run/secrets/github-app-key",
        ["Ollama:BaseUrl"] = "http://ollama.test:11434",
        ["Ollama:ReviewModel"] = "test-model",
        ["Ollama:EmbedModel"] = "test-embed-model"
    };

    [Fact]
    public void Builds_the_review_pipeline_and_its_consumer()
    {
        var builder = WorkerBuilder(Settings);
        using var host = builder.Build();

        Assert.Contains(builder.Services, service =>
            service.ServiceType == typeof(IReviewPipeline) && service.ImplementationType == typeof(ReviewPipeline));
        Assert.Contains(builder.Services, service =>
            service.ServiceType == typeof(IHostedService) && service.ImplementationType == typeof(ReviewJobConsumer));
        Assert.Contains(builder.Services, service =>
            service.ServiceType == typeof(IHostedService) && service.ImplementationType == typeof(PendingReviewsRequeuer));
    }

    [Theory]
    [InlineData("GitHub:AppId")]
    [InlineData("GitHub:PrivateKeyPath")]
    [InlineData("Ollama:BaseUrl")]
    [InlineData("Ollama:ReviewModel")]
    [InlineData("Ollama:EmbedModel")]
    public void Refuses_to_start_without_a_required_setting(string key)
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => WorkerBuilder(new Dictionary<string, string?>(Settings) { [key] = "" }));

        Assert.Equal($"{key} is not configured", exception.Message);
    }

    private static HostApplicationBuilder WorkerBuilder(Dictionary<string, string?> settings)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Development" });
        builder.Configuration.AddInMemoryCollection(settings);
        builder.Services.AddReviewWorker(builder.Configuration);

        return builder;
    }
}
