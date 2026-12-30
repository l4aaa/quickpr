using System.Text.Json;
using System.Text.Json.Serialization;
using QuickPR.Api.Features.Reviews.WatchReviews;
using QuickPR.Api.Security;
using QuickPR.Infrastructure;
using QuickPR.Infrastructure.Features.Repositories.GetInstallUrl;
using QuickPR.Infrastructure.Features.Repositories.GetRepositorySettings;
using QuickPR.Infrastructure.Features.Repositories.ListRepositories;
using QuickPR.Infrastructure.Features.Repositories.RecordInstalledRepositories;
using QuickPR.Infrastructure.Features.Repositories.UpdateRepositorySettings;
using QuickPR.Infrastructure.Features.Reviews.GetReview;
using QuickPR.Infrastructure.Features.Reviews.GetStatistics;
using QuickPR.Infrastructure.Features.Reviews.GiveFeedback;
using QuickPR.Infrastructure.Features.Reviews.ListReviews;
using QuickPR.Infrastructure.Features.Reviews.QueueReview;
using QuickPR.Infrastructure.Features.Reviews.WatchReviews;
using QuickPR.Infrastructure.GitHub;

var enums = new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false);

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddControllers().AddJsonOptions(options =>
{
    var json = options.JsonSerializerOptions;
    json.Converters.Add(enums);
    json.RespectNullableAnnotations = true;
    json.RespectRequiredConstructorParameters = true;
});
builder.Services.AddSignalR().AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(enums));
builder.Services
    .AddSharedInfrastructure(name =>
        builder.Configuration.GetConnectionString(name)
        ?? throw new InvalidOperationException($"Connection string {name} is not configured"))
    .AddGitHubApp(new GitHubAppOptions(Required("GitHub:AppId"), Required("GitHub:PrivateKeyPath")))
    .AddQueueReview()
    .AddListRepositories()
    .AddGetInstallUrl()
    .AddRecordInstalledRepositories()
    .AddGetRepositorySettings()
    .AddUpdateRepositorySettings()
    .AddListReviews()
    .AddGetReview()
    .AddGetStatistics()
    .AddGiveFeedback()
    .AddWatchReviews()
    .AddHostedService<ReviewProgressRelay>();
builder.Services.AddGitHubAuthentication(builder.Configuration);

var app = builder.Build();
await app.Services.MigrateDatabase();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapControllers();
app.MapHub<ReviewsHub>(ReviewsHub.Path);

app.Run();

string Required(string key) =>
    builder.Configuration[key] is { Length: > 0 } value
        ? value
        : throw new InvalidOperationException($"{key} is not configured");

public partial class Program;
