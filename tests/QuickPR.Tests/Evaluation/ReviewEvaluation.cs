using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;
using QuickPR.Application.Features.Reviews.Shared;
using QuickPR.Domain.Repositories;
using QuickPR.Domain.Reviews;
using QuickPR.Infrastructure.Features.Reviews.ProcessReview;
using Xunit.Abstractions;

namespace QuickPR.Tests;

public class ReviewEvaluation(ITestOutputHelper output)
{
    private const string Model = "qwen3.5:4b";
    private const string EmbedModel = "nomic-embed-text";
    private const string CasesVariable = "QUICKPR_EVALUATION_CASES";

    [EvaluationFact]
    public async Task Measures_planted_bugs_found_and_false_findings()
    {
        using var ollama = new SocketsHttpHandler();
        var llm = new OllamaLlmProvider(
            ollama, new OllamaOptions(EvaluationFactAttribute.OllamaUrl!, Model, EmbedModel), NullLogger<OllamaLlmProvider>.Instance);
        var analyzer = new ReviewAnalyzer(llm, new NoFeedback(), new NoFindingStore(), new NoProgress(), TimeProvider.System);
        List<CaseResult> results = [];

        var selected = Environment.GetEnvironmentVariable(CasesVariable) ?? "";

        foreach (var evaluation in EvaluationCase.LoadAll().Where(c => c.Name.Contains(selected)))
        {
            var result = await Measure(analyzer, evaluation);
            results.Add(result);
            output.WriteLine(result.ToString());
        }

        output.WriteLine($"TOTAL {Summary(results)}");
    }

    private async Task<CaseResult> Measure(ReviewAnalyzer analyzer, EvaluationCase evaluation)
    {
        var settings = new RepositorySettings(1);
        settings.Update(Strictness.Strict, [], null);
        var time = Stopwatch.StartNew();
        var analysis = await analyzer.Analyze(
            new Review(Guid.NewGuid(), 1, "head"), evaluation.Files, settings, CancellationToken.None);
        time.Stop();

        List<Severity> falseFindings = [];
        foreach (var finding in analysis.Findings)
        {
            var planted = evaluation.Bugs.Any(bug => bug.IsReportedBy(finding));
            if (!planted)
            {
                falseFindings.Add(finding.Severity);
            }

            output.WriteLine(
                $"  {(planted ? "found" : "false")}: {finding.Path}:{finding.Line} {finding.Category}/{finding.Severity} {finding.Message}");
        }

        return new CaseResult(
            evaluation.Name, evaluation.Bugs.Count(bug => analysis.Findings.Any(bug.IsReportedBy)),
            evaluation.Bugs.Count, falseFindings, analysis.FailedChunks, time.Elapsed);
    }

    private static string Summary(IEnumerable<CaseResult> results)
    {
        CaseResult[] all = [.. results];

        return new CaseResult(
            $"({all.Length} cases)", all.Sum(r => r.Found), all.Sum(r => r.Planted),
            [.. all.SelectMany(r => r.FalseFindings)], all.Sum(r => r.FailedChunks),
            TimeSpan.FromSeconds(all.Sum(r => r.Time.TotalSeconds))).ToString();
    }

    private record CaseResult(
        string Name, int Found, int Planted, IReadOnlyList<Severity> FalseFindings, int FailedChunks, TimeSpan Time)
    {
        public override string ToString() =>
            $"{Name}: found {Found}/{Planted}, false {FalseFindings.Count} "
            + $"(high {Count(Severity.High)}, medium {Count(Severity.Medium)}, low {Count(Severity.Low)}), "
            + $"failed chunks {FailedChunks}, {Time.TotalSeconds:0} s";

        private int Count(Severity severity) => FalseFindings.Count(s => s == severity);
    }

    private sealed class NoFeedback : IFeedbackExamples
    {
        public Task<IReadOnlyList<IReadOnlyList<FeedbackExample>>> SimilarTo(
            IReadOnlyList<DiffChunk> chunks, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<IReadOnlyList<FeedbackExample>>>([.. chunks.Select(_ => Array.Empty<FeedbackExample>())]);
    }

    private sealed class NoFindingStore : IFindingStore
    {
        public Task Replace(Guid reviewId, IReadOnlyList<Finding> findings, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }

    private sealed class NoProgress : IReviewProgress
    {
        public Task Report(ReviewProgress progress, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
