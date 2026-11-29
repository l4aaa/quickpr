using QuickPR.Domain.PullRequests;
using QuickPR.Domain.Repositories;

namespace QuickPR.Application.Features.Reviews.QueueReview;

public record QueueReviewCommand(
    string DeliveryId,
    Repository Repository,
    PullRequest PullRequest,
    string HeadSha,
    bool IsOpen,
    bool IsDraft,
    bool IsByBot);
