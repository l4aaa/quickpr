using System.Text.RegularExpressions;
using QuickPR.Application.Features.Reviews.ProcessReview.Fetching;
using QuickPR.Domain.Reviews;

namespace QuickPR.Tests;

public partial record EvaluationCase(
    string Name, IReadOnlyList<PlantedBug> Bugs, IReadOnlyList<ReviewableFile> Files)
{
    public static IReadOnlyList<EvaluationCase> LoadAll() =>
    [
        .. Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Evaluation", "Cases"), "*.diff")
            .Order(StringComparer.Ordinal)
            .Select(file => Parse(Path.GetFileNameWithoutExtension(file), File.ReadAllText(file)))
    ];

    public static EvaluationCase Parse(string name, string text)
    {
        var sections = FileHeader().Split(text.ReplaceLineEndings("\n"));

        return new EvaluationCase(
            name,
            [.. sections[0].Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(ParseBug)],
            [.. sections.Skip(1).Select(ParseFile).OfType<ReviewableFile>()]);
    }

    private static PlantedBug ParseBug(string line)
    {
        var match = BugLine().Match(line);
        if (!match.Success)
        {
            throw new FormatException($"Not a planted bug: {line}");
        }

        return new PlantedBug(
            match.Groups["path"].Value,
            [.. match.Groups["lines"].Value.Split(',').Select(int.Parse)],
            new Regex(match.Groups["named"].Value, RegexOptions.IgnoreCase),
            match.Groups["description"].Value);
    }

    private static ReviewableFile? ParseFile(string section)
    {
        var path = NewPath().Match(section);
        var patch = section.IndexOf("@@ ", StringComparison.Ordinal);

        return path.Success && patch >= 0
            ? new ReviewableFile(path.Groups[1].Value, section[patch..].TrimEnd('\n'))
            : null;
    }

    [GeneratedRegex(@"^diff --git .*\n", RegexOptions.Multiline)]
    private static partial Regex FileHeader();

    [GeneratedRegex(@"^bug (?<path>\S+):(?<lines>\d+(,\d+)*) /(?<named>[^/]+)/ (?<description>.+)$")]
    private static partial Regex BugLine();

    [GeneratedRegex(@"^\+\+\+ b/(.+)$", RegexOptions.Multiline)]
    private static partial Regex NewPath();
}

public record PlantedBug(string Path, IReadOnlyList<int> Lines, Regex NamedBy, string Description)
{
    public bool IsReportedBy(Finding finding) =>
        finding.Path == Path && Lines.Contains(finding.Line) && NamedBy.IsMatch(finding.Message);
}
