using QuickPR.Domain.Repositories;

namespace QuickPR.Api.Features.Repositories.UpdateRepositorySettings;

public record UpdateRepositorySettingsRequest(
    Strictness Strictness,
    IReadOnlyList<string> IgnoredPaths,
    string? CustomInstructions);
