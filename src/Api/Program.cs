using QuickPR.Api.Authentication;
using QuickPR.Api.Authentication.GetCurrentUser;
using QuickPR.Api.Authentication.SignIn;
using QuickPR.Api.Authentication.SignOut;
using QuickPR.Api.Repositories.ListRepositories;
using QuickPR.Api.Webhooks.ReceiveGitHubWebhook;
using QuickPR.Application.Repositories.ListRepositories;
using QuickPR.Application.Reviews.QueueReview;
using QuickPR.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(name =>
    builder.Configuration.GetConnectionString(name)
    ?? throw new InvalidOperationException($"Connection string {name} is not configured"));
builder.Services.AddScoped<QueueReviewHandler>();
builder.Services.AddScoped<ListRepositoriesHandler>();
builder.Services.AddGitHubAuthentication(builder.Configuration);

var app = builder.Build();
await app.Services.MigrateDatabase();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapReceiveGitHubWebhook();
app.MapSignIn();
app.MapGetCurrentUser();
app.MapSignOut();
app.MapListRepositories();

app.Run();

public partial class Program;
