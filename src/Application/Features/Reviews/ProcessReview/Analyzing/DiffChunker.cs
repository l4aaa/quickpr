using System.Text;
using System.Text.RegularExpressions;
using QuickPR.Application.Features.Reviews.ProcessReview.Fetching;

namespace QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;

public static partial class DiffChunker
{
    public const int MaxChunkCharacters = 6000;
    private const int MaxLineCharacters = 1000;

    public static IEnumerable<DiffChunk> Split(ReviewableFile file)
    {
        var text = new StringBuilder();
        Dictionary<int, string> addedLines = [];
        var newLine = 0;

        foreach (var line in file.Patch.Split('\n').Select(line => line.TrimEnd('\r')))
        {
            if (HunkHeader().Match(line) is { Success: true } hunk)
            {
                newLine = int.Parse(hunk.Groups[1].Value);
                continue;
            }

            if (line.Length == 0 || line[0] == '\\')
            {
                continue;
            }

            var kind = line[0];
            var number = kind == '-' ? (int?)null : newLine++;
            if (line.Length > MaxLineCharacters)
            {
                continue;
            }

            var rendered = $"{number,6} {kind} {line[1..]}\n";
            if (text.Length > 0 && text.Length + rendered.Length > MaxChunkCharacters)
            {
                if (addedLines.Count > 0)
                {
                    yield return new DiffChunk(file.Path, text.ToString(), addedLines);
                }

                text.Clear();
                addedLines = [];
            }

            text.Append(rendered);
            if (kind == '+')
            {
                addedLines[number!.Value] = line[1..];
            }
        }

        if (addedLines.Count > 0)
        {
            yield return new DiffChunk(file.Path, text.ToString(), addedLines);
        }
    }

    [GeneratedRegex(@"^@@ -\d+(?:,\d+)? \+(\d+)(?:,\d+)? @@")]
    private static partial Regex HunkHeader();
}

public record DiffChunk(string Path, string Text, IReadOnlyDictionary<int, string> AddedLines);
