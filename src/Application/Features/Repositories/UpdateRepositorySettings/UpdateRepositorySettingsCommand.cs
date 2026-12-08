using QuickPR.Domain.Repositories;

namespace QuickPR.Application.Features.Repositories.UpdateRepositorySettings;

public record UpdateRepositorySettingsCommand(
    string UserAccessToken,
    long RepositoryId,
    Strictness Strictness,
    IReadOnlyList<string> IgnoredPaths,
    string? CustomInstructions);
