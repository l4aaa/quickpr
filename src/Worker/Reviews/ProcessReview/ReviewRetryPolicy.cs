namespace QuickPR.Worker.Reviews.ProcessReview;

public record ReviewRetryPolicy(int MaxAttempts, TimeSpan Delay);
