using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using QuickPR.Application.Features.Reviews.ProcessReview.Analyzing;
using QuickPR.Infrastructure.Persistence;

namespace QuickPR.Infrastructure.Features.Reviews.ProcessReview;

internal class FeedbackExamples(
    QuickPrDbContext db, OllamaEmbedder embedder, ILogger<FeedbackExamples> logger) : IFeedbackExamples
{
    public const int MaxExamples = 3;
    public const double MaxDistance = 0.45;
    private const int MaxNewEmbeddings = 100;

    public async Task<IReadOnlyList<IReadOnlyList<FeedbackExample>>> SimilarTo(
        IReadOnlyList<DiffChunk> chunks, CancellationToken cancellationToken)
    {
        try
        {
            if (chunks.Count > 0 && await db.FindingFeedback.AnyAsync(cancellationToken))
            {
                await EmbedNewFeedback(cancellationToken);
                return await FindNearest(chunks, cancellationToken);
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException
                                          && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Could not embed feedback, reviewing without examples");
        }

        return [.. chunks.Select(_ => Array.Empty<FeedbackExample>())];
    }

    private async Task EmbedNewFeedback(CancellationToken cancellationToken)
    {
        var findings = await db.Database.SqlQuery<NewFinding>($"""
            SELECT finding."Id", finding."LineText", finding."Message"
            FROM "Findings" finding
            WHERE EXISTS (SELECT 1 FROM "FindingFeedback" feedback WHERE feedback."FindingId" = finding."Id")
              AND NOT EXISTS (SELECT 1 FROM "FindingEmbeddings" embedding WHERE embedding."FindingId" = finding."Id")
            ORDER BY finding."Id" DESC
            LIMIT {MaxNewEmbeddings}
            """).ToListAsync(cancellationToken);
        if (findings.Count == 0)
        {
            return;
        }

        var embeddings = await embedder.Embed(
            [.. findings.Select(finding => $"search_document: {finding.LineText}\n{finding.Message}")], cancellationToken);
        foreach (var (finding, embedding) in findings.Zip(embeddings))
        {
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO "FindingEmbeddings" ("FindingId", "Embedding")
                VALUES ({finding.Id}, CAST({Vector(embedding)} AS vector))
                ON CONFLICT ("FindingId") DO NOTHING
                """, cancellationToken);
        }
    }

    private async Task<IReadOnlyList<IReadOnlyList<FeedbackExample>>> FindNearest(
        IReadOnlyList<DiffChunk> chunks, CancellationToken cancellationToken)
    {
        var embeddings = await embedder.Embed(
            [.. chunks.Select(chunk => $"search_query: {string.Join('\n', chunk.AddedLines.Values)}")], cancellationToken);
        List<IReadOnlyList<FeedbackExample>> examples = [];
        foreach (var embedding in embeddings)
        {
            examples.Add(await Nearest(Vector(embedding), cancellationToken));
        }

        return examples;
    }

    private Task<List<FeedbackExample>> Nearest(string vector, CancellationToken cancellationToken) =>
        db.Database.SqlQuery<FeedbackExample>($"""
            SELECT finding."LineText", finding."Message", vote."Helpful",
                   (SELECT feedback."Reason"
                    FROM "FindingFeedback" feedback
                    WHERE feedback."FindingId" = finding."Id"
                      AND feedback."Helpful" = vote."Helpful"
                      AND feedback."Reason" IS NOT NULL
                    ORDER BY feedback."UserId"
                    LIMIT 1) AS "Reason"
            FROM (SELECT "FindingId", SUM(CASE WHEN "Helpful" THEN 1 ELSE -1 END) > 0 AS "Helpful"
                  FROM "FindingFeedback"
                  GROUP BY "FindingId"
                  HAVING SUM(CASE WHEN "Helpful" THEN 1 ELSE -1 END) <> 0) vote
            JOIN "Findings" finding ON finding."Id" = vote."FindingId"
            JOIN "FindingEmbeddings" embedding ON embedding."FindingId" = finding."Id"
            WHERE embedding."Embedding" <=> CAST({vector} AS vector) <= {MaxDistance}
            ORDER BY embedding."Embedding" <=> CAST({vector} AS vector)
            LIMIT {MaxExamples}
            """).ToListAsync(cancellationToken);

    private static string Vector(float[] embedding) =>
        $"[{string.Join(',', embedding.Select(value => value.ToString("R", CultureInfo.InvariantCulture)))}]";

    private record NewFinding(Guid Id, string LineText, string Message);
}
