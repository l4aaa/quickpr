using QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;

namespace QuickPR.Tests;

public class EvaluationCaseTests
{
    [Fact]
    public void Every_planted_bug_is_on_added_lines_that_reach_the_model()
    {
        var cases = EvaluationCase.LoadAll();

        Assert.NotEmpty(cases);
        Assert.All(cases, evaluation =>
        {
            var added = evaluation.Files
                .SelectMany(DiffChunker.Split)
                .SelectMany(chunk => chunk.AddedLines.Keys.Select(line => (chunk.Path, line)))
                .ToHashSet();

            Assert.NotEmpty(added);
            Assert.All(evaluation.Bugs, bug => Assert.All(bug.Lines, line => Assert.Contains((bug.Path, line), added)));
        });
    }
}
