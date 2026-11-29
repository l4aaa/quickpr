namespace QuickPR.Worker.Features.Reviews.ProcessReview;

public record ReviewRetryPolicy(int MaxAttempts, TimeSpan Delay);
