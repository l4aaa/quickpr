namespace QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;

public class TruncatedModelResponseException() : Exception("The model's answer was cut off at the output limit");
