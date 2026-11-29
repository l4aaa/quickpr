using QuickPR.Api.Security;
using QuickPR.Infrastructure;
using QuickPR.Infrastructure.Features.Repositories.ListRepositories;
using QuickPR.Infrastructure.Features.Reviews.QueueReview;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services
    .AddSharedInfrastructure(name =>
        builder.Configuration.GetConnectionString(name)
        ?? throw new InvalidOperationException($"Connection string {name} is not configured"))
    .AddQueueReview()
    .AddListRepositories();
builder.Services.AddGitHubAuthentication(builder.Configuration);

var app = builder.Build();
await app.Services.MigrateDatabase();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapControllers();

app.Run();

public partial class Program;
