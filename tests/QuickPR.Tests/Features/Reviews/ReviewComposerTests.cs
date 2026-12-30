using QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;
using QuickPR.Application.Features.Reviews.ProcessReview.Publishing;
using QuickPR.Domain.Reviews;

namespace QuickPR.Tests;

public class ReviewComposerTests
{
    private static readonly Guid ReviewId = Guid.NewGuid();

    [Fact]
    public void Summary_carries_the_hidden_marker_and_reports_what_was_not_reviewed()
    {
        var draft = Compose([Finding()], new AnalysisResult([], 3, 1, 2, 4), repeats: 5);

        Assert.StartsWith($"<!-- quickpr-review:{ReviewId} -->\n", draft.Body);
        Assert.Contains("QuickPR found 1 possible problem.", draft.Body);
        Assert.Contains("- 1 of 6 parts of the diff could not be reviewed.", draft.Body);
        Assert.Contains("- 2 of 6 parts of the diff were not reviewed because of the size and time limits.", draft.Body);
        Assert.Contains("- 4 findings were dropped", draft.Body);
        Assert.Contains("- 5 findings were left out because they were already posted", draft.Body);
    }

    [Fact]
    public void A_clean_review_has_only_the_summary()
    {
        var draft = Compose([], new AnalysisResult([], 1, 0, 0, 0));

        Assert.Equal($"<!-- quickpr-review:{ReviewId} -->\nQuickPR found no problems. Comments come from a small local model and can be wrong.", draft.Body);
        Assert.Empty(draft.Comments);
        Assert.Equal(draft.Body, draft.BodyWithoutComments);
    }

    [Fact]
    public void Summary_uses_the_singular_for_one()
    {
        var draft = Compose([Finding()], new AnalysisResult([], 1, 0, 1, 1), repeats: 1);

        Assert.Contains("- 1 of 2 parts of the diff was not reviewed", draft.Body);
        Assert.Contains("- 1 finding was dropped because it was malformed, over the limit of 5 per part, or did not match a changed line.", draft.Body);
        Assert.Contains("- 1 finding was left out because it was already posted on an unchanged line.", draft.Body);
    }

    [Fact]
    public void A_review_with_only_repeats_found_no_new_problems()
    {
        var draft = Compose([], new AnalysisResult([], 1, 0, 0, 0), repeats: 2);

        Assert.Contains("QuickPR found no new problems.", draft.Body);
    }

    [Fact]
    public void Each_finding_becomes_a_comment_on_its_line()
    {
        var draft = Compose([Finding(path: "src/a.py", line: 7, message: "Divides by zero")]);

        var comment = Assert.Single(draft.Comments);
        Assert.Equal(("src/a.py", 7), (comment.Path, comment.Line));
        Assert.Equal("**Bug, high severity**\n\nDivides by zero", comment.Body);
    }

    [Fact]
    public void Without_comments_the_findings_are_listed_in_the_body()
    {
        var draft = Compose([Finding(path: "a.py", line: 3, message: "Wrong")]);

        Assert.StartsWith(draft.Body, draft.BodyWithoutComments);
        Assert.EndsWith("- a\\.py, line 3: **Bug, high severity** Wrong", draft.BodyWithoutComments);
    }

    [Theory]
    [InlineData("Ask @octocat", "Ask \\@\u2060octocat")]
    [InlineData("See #12", "See \\#\u206012")]
    [InlineData("<img src=x>", "\\<img src\\=x\\>")]
    [InlineData("[click](https://evil.test)", "\\[click\\]\\(https\\:\\/\\/evil\\.test\\)")]
    [InlineData("**bold**\n# heading", "\\*\\*bold\\*\\* \\#\u2060 heading")]
    [InlineData("Plain words stay", "Plain words stay")]
    public void Model_text_cannot_mention_link_or_format(string message, string expected)
    {
        var draft = Compose([Finding(message: message)]);

        Assert.Equal($"**Bug, high severity**\n\n{expected}", Assert.Single(draft.Comments).Body);
    }

    [Fact]
    public void A_safe_code_suggestion_becomes_a_suggestion_block_with_the_line_indentation()
    {
        var draft = Compose(
            [Finding(line: 2, suggestion: "return total / max(len(items), 1)")],
            addedLines: new Dictionary<(string, int), string> { [("a.py", 2)] = "    return total / len(items)" });

        Assert.EndsWith("\n\n```suggestion\n    return total / max(len(items), 1)\n```", Assert.Single(draft.Comments).Body);
    }

    [Theory]
    [InlineData("Check that items is not empty before dividing.")]
    [InlineData("Use return total / max(len(items), 1) instead.")]
    [InlineData("if not items: return 0\nreturn total / len(items)")]
    [InlineData("return total / len(items) ``` @octocat")]
    [InlineData("return total / len(items)")]
    [InlineData("x = 1")]
    public void Other_suggestions_are_shown_as_plain_text(string suggestion)
    {
        var draft = Compose(
            [Finding(line: 2, suggestion: suggestion)],
            addedLines: new Dictionary<(string, int), string> { [("a.py", 2)] = "    return total / len(items)" });

        var body = Assert.Single(draft.Comments).Body;
        Assert.DoesNotContain("```", body);
        Assert.Contains($"\n\nSuggestion: {UntrustedText.Escape(suggestion)}", body);
    }

    private static ReviewDraft Compose(
        IReadOnlyList<Finding> findings,
        AnalysisResult? analysis = null,
        int repeats = 0,
        Dictionary<(string, int), string>? addedLines = null) =>
        ReviewComposer.Compose(
            ReviewId, analysis ?? new AnalysisResult(findings, 1, 0, 0, 0), findings, repeats, addedLines ?? []);

    private static Finding Finding(
        string path = "a.py", int line = 1, string message = "Message", string? suggestion = null) =>
        new(Guid.NewGuid(), ReviewId, path, line, "return total / len(items)", FindingCategory.Bug, Severity.High,
            message, suggestion);
}
