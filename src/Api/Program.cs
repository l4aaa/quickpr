using QuickPR.Api.Webhooks.ReceiveGitHubWebhook;
using QuickPR.Application.Reviews.QueueReview;
using QuickPR.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(name =>
    builder.Configuration.GetConnectionString(name)
    ?? throw new InvalidOperationException($"Connection string {name} is not configured"));
builder.Services.AddScoped<QueueReviewHandler>();

var app = builder.Build();
await app.Services.MigrateDatabase();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapReceiveGitHubWebhook();

app.Run();

public partial class Program;
