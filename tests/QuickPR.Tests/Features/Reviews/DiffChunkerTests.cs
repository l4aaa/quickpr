using QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;
using QuickPR.Application.Features.Reviews.ProcessReview.Fetching;

namespace QuickPR.Tests;

public class DiffChunkerTests
{
    [Fact]
    public void Numbers_lines_as_they_appear_in_the_new_file()
    {
        const string patch = "@@ -3,3 +3,3 @@ header\n keep\n-old\n+new\n keep too\n@@ -20 +20,2 @@\r\n+++counter;\r\n+last\n\\ No newline at end of file";

        var chunk = Assert.Single(DiffChunker.Split(new ReviewableFile("a.c", patch)));

        Assert.Equal(
            "     3   keep\n       - old\n     4 + new\n     5   keep too\n    20 + ++counter;\n    21 + last\n",
            chunk.Text);
        Assert.Equal(new Dictionary<int, string> { [4] = "new", [20] = "++counter;", [21] = "last" }, chunk.AddedLines);
    }

    [Fact]
    public void Splits_a_large_file_without_losing_or_renumbering_lines()
    {
        var patch = "@@ -0,0 +1,500 @@\n" + string.Join('\n', Enumerable.Range(1, 500).Select(n => $"+value_{n} = {n}"));

        var chunks = DiffChunker.Split(new ReviewableFile("big.py", patch)).ToList();

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, chunk => Assert.InRange(chunk.Text.Length, 1, DiffChunker.MaxChunkCharacters));
        var lines = chunks.SelectMany(chunk => chunk.AddedLines).ToList();
        Assert.Equal(Enumerable.Range(1, 500), lines.Select(line => line.Key));
        Assert.All(lines, line => Assert.Equal($"value_{line.Key} = {line.Key}", line.Value));
    }

    [Fact]
    public void Leaves_out_very_long_lines_but_keeps_counting_them()
    {
        var patch = $"@@ -0,0 +1,3 @@\n+first\n+{new string('x', 5000)}\n+third";

        var chunk = Assert.Single(DiffChunker.Split(new ReviewableFile("min.js", patch)));

        Assert.Equal([1, 3], chunk.AddedLines.Keys);
    }

    [Fact]
    public void Produces_nothing_for_a_patch_that_only_removes_lines()
    {
        Assert.Empty(DiffChunker.Split(new ReviewableFile("a.go", "@@ -1,2 +0,0 @@\n-a\n-b")));
    }
}
