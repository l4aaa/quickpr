using QuickPR.Domain.Reviews;

namespace QuickPR.Domain.Repositories;

public class RepositorySettings(long repositoryId)
{
    public const int MaxIgnoredPaths = 50;
    public const int MaxPatternCharacters = 200;
    public const int MaxCustomInstructionsCharacters = 2000;

    public long RepositoryId { get; private set; } = repositoryId;

    public Strictness Strictness { get; private set; } = Strictness.Normal;

    public string[] IgnoredPaths { get; private set; } = [];

    public string? CustomInstructions { get; private set; }

    public Severity MinimumSeverity => Strictness switch
    {
        Strictness.Relaxed => Severity.High,
        Strictness.Normal => Severity.Medium,
        _ => Severity.Low
    };

    public bool Update(Strictness strictness, IEnumerable<string> ignoredPaths, string? customInstructions)
    {
        string[] paths = [.. ignoredPaths.Select(path => path?.Trim() ?? "").Where(path => path.Length > 0).Distinct()];
        var instructions = customInstructions?.Trim();
        if (!Enum.IsDefined(strictness)
            || paths.Length > MaxIgnoredPaths
            || paths.Any(path => path.Length > MaxPatternCharacters || path.Any(char.IsControl))
            || instructions?.Length > MaxCustomInstructionsCharacters)
        {
            return false;
        }

        Strictness = strictness;
        IgnoredPaths = paths;
        CustomInstructions = string.IsNullOrEmpty(instructions) ? null : instructions;
        return true;
    }
}
