using System.Text;
using System.Text.RegularExpressions;

namespace QuickPR.Application.Features.Reviews.ProcessReview.Publishing;

public static partial class UntrustedText
{
    private const char WordJoiner = '⁠';
    private const int MaxSuggestionCharacters = 500;

    public static string Escape(string text)
    {
        var escaped = new StringBuilder(text.Length * 2);
        foreach (var character in text)
        {
            if (char.IsControl(character))
            {
                escaped.Append(' ');
            }
            else if (char.IsAscii(character) && (char.IsPunctuation(character) || char.IsSymbol(character)))
            {
                escaped.Append('\\').Append(character);
                if (character is '@' or '#')
                {
                    escaped.Append(WordJoiner);
                }
            }
            else
            {
                escaped.Append(character);
            }
        }

        return escaped.ToString();
    }

    public static string? SuggestedLine(string? suggestion, string originalLine)
    {
        var code = suggestion?.Trim();
        var original = originalLine.Trim();
        if (string.IsNullOrEmpty(code)
            || code.Length > MaxSuggestionCharacters
            || code.Any(character => char.IsControl(character) && character != '\t')
            || code.Contains("```", StringComparison.Ordinal)
            || code.EndsWith('.')
            || code == original
            || !SharesMostWords(code, original))
        {
            return null;
        }

        return originalLine[..^originalLine.TrimStart().Length] + code;
    }

    private static bool SharesMostWords(string code, string original)
    {
        string[] words = [.. Word().Matches(original).Select(match => match.Value).Distinct()];
        var codeWords = Word().Matches(code).Select(match => match.Value).ToHashSet();

        return words.Length > 0 && words.Count(codeWords.Contains) * 2 >= words.Length;
    }

    [GeneratedRegex(@"\w{2,}")]
    private static partial Regex Word();
}
