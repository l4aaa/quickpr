using QuickPR.Worker.Features.Reviews.ProcessReview;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddReviewWorker(builder.Configuration);

builder.Build().Run();
