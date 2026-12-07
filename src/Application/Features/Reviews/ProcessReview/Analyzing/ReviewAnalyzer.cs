using QuickPR.Application.Features.Reviews.ProcessReview.Fetching;
using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;

public class ReviewAnalyzer(ILlmProvider llm, IFindingStore store, TimeProvider time)
{
    public const int MaxChunks = 25;
    private const int AttemptsPerChunk = 2;

    private static readonly TimeSpan MaxAnalysisTime = TimeSpan.FromMinutes(20);

    private static readonly string Instructions = LoadPrompt("review-v1.md");

    public async Task<AnalysisResult> Analyze(
        Review review, IReadOnlyList<ReviewableFile> files, CancellationToken cancellationToken)
    {
        DiffChunk[] chunks = [.. files.SelectMany(DiffChunker.Split)];
        List<Finding> anchored = [];
        var reviewed = 0;
        var failed = 0;
        var rejected = 0;
        var started = time.GetUtcNow();

        foreach (var chunk in chunks.Take(MaxChunks))
        {
            if (time.GetUtcNow() - started >= MaxAnalysisTime)
            {
                break;
            }

            if (await ReviewChunk(chunk, cancellationToken) is not { } response)
            {
                failed++;
                continue;
            }

            reviewed++;
            var kept = response.Findings.Take(ModelResponse.MaxFindingsPerChunk).ToArray();
            rejected += response.Malformed + response.Findings.Count - kept.Length;
            foreach (var modelFinding in kept)
            {
                if (FindingFilter.Anchor(review.Id, chunk, modelFinding) is { } finding)
                {
                    anchored.Add(finding);
                }
                else
                {
                    rejected++;
                }
            }
        }

        if (failed > 0 && reviewed == 0)
        {
            throw new InvalidModelResponseException();
        }

        var findings = FindingFilter.Rank(anchored);
        await store.Replace(review.Id, findings, cancellationToken);

        return new AnalysisResult(findings, reviewed, failed, chunks.Length - reviewed - failed, rejected);
    }

    private async Task<ParsedResponse?> ReviewChunk(DiffChunk chunk, CancellationToken cancellationToken)
    {
        var request = new LlmRequest(Instructions, $"File: {chunk.Path}\n\n{chunk.Text}", ModelResponse.Schema);

        for (var attempt = 1; attempt <= AttemptsPerChunk; attempt++)
        {
            if (await Complete(request, cancellationToken) is { } response
                && ModelResponse.Parse(response) is { } parsed)
            {
                return parsed;
            }
        }

        return null;
    }

    private async Task<string?> Complete(LlmRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await llm.CompleteJson(request, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException
                                          && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private static string LoadPrompt(string name)
    {
        var assembly = typeof(ReviewAnalyzer).Assembly;
        using var stream = assembly.GetManifestResourceStream(name)
                           ?? throw new InvalidOperationException($"Prompt {name} is missing");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}
