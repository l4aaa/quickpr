using QuickPR.Domain.Repositories;

namespace QuickPR.Application.Features.Repositories.GetRepositorySettings;

public record RepositorySettingsView(
    Strictness Strictness,
    IReadOnlyList<string> IgnoredPaths,
    string? CustomInstructions);
