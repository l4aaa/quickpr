BEGIN;

DELETE FROM "FindingFeedback" WHERE "FindingId" IN (
    SELECT finding."Id" FROM "Findings" finding
    JOIN "Reviews" review ON review."Id" = finding."ReviewId"
    WHERE review."PullRequestId" < 0);
DELETE FROM "Findings" WHERE "ReviewId" IN (SELECT "Id" FROM "Reviews" WHERE "PullRequestId" < 0);
DELETE FROM "Reviews" WHERE "PullRequestId" < 0;
DELETE FROM "PullRequests" WHERE "Id" < 0;

INSERT INTO "Repositories" ("Id", "FullName", "InstallationId")
VALUES (:repository_id, :'repository', 0)
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO "RepositorySettings" ("RepositoryId", "Strictness", "IgnoredPaths", "CustomInstructions")
VALUES (:repository_id, 'Strict', ARRAY['**/*.lock', 'docs/**'], 'Prices are in cents. Focus on security in src/auth.')
ON CONFLICT ("RepositoryId") DO NOTHING;

INSERT INTO "PullRequests" ("Id", "RepositoryId", "Number", "Title")
SELECT -number, :repository_id, number, (ARRAY[
    'Add rate limiting to the login endpoint', 'Cache product prices', 'Export orders as CSV',
    'Fix rounding in invoice totals', 'Move search to a background job', 'Retry failed payments',
    'Show stock levels on the product page', 'Clean up the user repository'])[1 + number % 8]
FROM generate_series(1, 30) number;

CREATE TEMPORARY TABLE demo_reviews ON COMMIT DROP AS
SELECT number, finished, uuidv7(finished - clock_timestamp()) AS id,
       CASE WHEN number % 13 = 5 THEN 'Failed' WHEN number % 6 = 2 THEN 'Skipped' ELSE 'Completed' END AS status
FROM generate_series(1, 60) number,
     LATERAL (SELECT now() - interval '80 days' * power((60 - number) / 60.0, 1.2) - interval '5 minutes' AS finished);

INSERT INTO "Reviews" ("Id", "PullRequestId", "HeadSha", "Status", "SkipReason", "StartedAt", "FinishedAt")
SELECT id, -(1 + (number - 1) / 2), encode(sha256(number::text::bytea), 'hex')::varchar(40), status,
       CASE WHEN status = 'Skipped' THEN (ARRAY['Draft', 'Outdated', 'TooManyLines', 'ByBot'])[1 + number / 6 % 4] END,
       finished - make_interval(secs => CASE status WHEN 'Skipped' THEN 2 ELSE 25 + number * 37 % 90 END),
       finished
FROM demo_reviews;

INSERT INTO "Findings" ("Id", "ReviewId", "Path", "Line", "LineText", "Category", "Severity", "Message", "Suggestion")
SELECT gen_random_uuid(), review.id, sample.path, sample.line, sample.line_text,
       sample.category, sample.severity, sample.message, sample.suggestion
FROM demo_reviews review
JOIN (VALUES
    (0, 'src/orders/repository.py', 42, 'cursor.execute(f"SELECT * FROM orders WHERE customer = ''{name}''")', 'Security', 'High',
     'User input is put into the SQL text, so a crafted name can read or change other data.', 'cursor.execute("SELECT * FROM orders WHERE customer = %s", (name,))'),
    (1, 'src/cart/total.ts', 18, 'for (let i = 0; i <= items.length; i++) {', 'Bug', 'High',
     'The loop runs one step too far and reads an undefined item.', 'for (let i = 0; i < items.length; i++) {'),
    (2, 'src/payments/charge.py', 67, 'except Exception: pass', 'Bug', 'Medium',
     'A failed charge is ignored, so the order is marked as paid.', NULL),
    (3, 'src/search/index.ts', 91, 'const matches = products.filter((p) => ids.includes(p.id))', 'Performance', 'Medium',
     'Every product searches the whole list of ids. A Set makes this much faster for long lists.', NULL),
    (4, 'src/users/Profile.tsx', 25, 'return <h2>{user.name}</h2>', 'Bug', 'Medium',
     'user is null until the request finishes, so the first render fails.', 'return <h2>{user?.name}</h2>'),
    (5, 'src/export/csv.go', 33, 'file, _ := os.Create(path)', 'Bug', 'Low',
     'The error is ignored, so a missing folder fails later with a confusing message.', NULL),
    (6, 'src/auth/token.ts', 12, 'console.log("token", token)', 'Security', 'Medium',
     'The access token is written to the log, where others can read it.', NULL),
    (7, 'src/orders/format.js', 54, 'function f(a, b, c) {', 'Maintainability', 'Low',
     'The names do not say what the function expects.', NULL)
) AS sample(number, path, line, line_text, category, severity, message, suggestion)
    ON (review.number * 5 + sample.number * 3) % 8 < 1 + review.number % 4
WHERE review.status = 'Completed';

INSERT INTO "FindingFeedback" ("FindingId", "UserId", "Helpful", "Reason")
SELECT id, 0, helpful, CASE WHEN NOT helpful AND position % 3 = 0 THEN 'This is already checked by the caller.' END
FROM (
    SELECT finding."Id" AS id, position,
           position * 7 % 20 < 6 + review.number / 6 AS helpful
    FROM demo_reviews review
    JOIN (SELECT "Id", "ReviewId", row_number() OVER (ORDER BY "ReviewId", "Path") AS position FROM "Findings") finding
        ON finding."ReviewId" = review.id
) votes
WHERE position % 5 <> 0;

COMMIT;
