using QuickPR.Application.Features.Reviews.ProcessReview.Fetching;
using QuickPR.Application.Features.Reviews.Shared;
using QuickPR.Domain.Repositories;
using QuickPR.Domain.Reviews;

namespace QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;

public class ReviewAnalyzer(ILlmProvider llm, IFindingStore store, IReviewProgress progress, TimeProvider time)
{
    public const int MaxChunks = 25;
    private const int AttemptsPerChunk = 2;
    private const string NotesTag = "repository-notes";

    private static readonly TimeSpan MaxAnalysisTime = TimeSpan.FromMinutes(20);

    private static readonly string Instructions = LoadPrompt("review-v2.md");

    public async Task<AnalysisResult> Analyze(
        Review review,
        IReadOnlyList<ReviewableFile> files,
        RepositorySettings settings,
        CancellationToken cancellationToken)
    {
        DiffChunk[] chunks = [.. files.SelectMany(DiffChunker.Split)];
        var notes = Notes(settings.CustomInstructions);
        List<Finding> anchored = [];
        var reviewed = 0;
        var failed = 0;
        var rejected = 0;
        var started = time.GetUtcNow();
        var planned = Math.Min(chunks.Length, MaxChunks);
        await Report(review, 0, planned, cancellationToken);

        foreach (var chunk in chunks.Take(MaxChunks))
        {
            if (time.GetUtcNow() - started >= MaxAnalysisTime)
            {
                break;
            }

            var response = await ReviewChunk(chunk, notes, cancellationToken);
            await Report(review, reviewed + failed + 1, planned, cancellationToken);
            if (response is null)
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

        var findings = FindingFilter.Rank(anchored, settings.MinimumSeverity);
        await store.Replace(review.Id, findings, cancellationToken);

        return new AnalysisResult(findings, reviewed, failed, chunks.Length - reviewed - failed, rejected);
    }

    private async Task<ParsedResponse?> ReviewChunk(
        DiffChunk chunk, string notes, CancellationToken cancellationToken)
    {
        var request = new LlmRequest(
            Instructions, $"{notes}File: {chunk.Path}\n\n{chunk.Text}", ModelResponse.Schema);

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
                                              or TruncatedModelResponseException
                                          && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private Task Report(Review review, int done, int planned, CancellationToken cancellationToken) =>
        progress.Report(new ReviewProgress(review.Id, ReviewStatus.Running, done, planned), cancellationToken);

    private static string Notes(string? customInstructions)
    {
        if (customInstructions is null)
        {
            return "";
        }

        var text = new string([.. customInstructions.Where(c => c == '\n' || !char.IsControl(c))]);
        while (text.Contains(NotesTag, StringComparison.OrdinalIgnoreCase))
        {
            text = text.Replace(NotesTag, "", StringComparison.OrdinalIgnoreCase);
        }

        return $"<{NotesTag}>\n{text}\n</{NotesTag}>\n\n";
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
