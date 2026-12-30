# QuickPR

A GitHub App plus web dashboard. Each opened or updated pull request is reviewed by a small local LLM (Ollama), which posts line-level comments and improves from developer feedback. University / portfolio project: one deployment, no billing or multi-tenancy. Full specification in `docs/spec.md`, setup in `docs/development.md`.

## Status

M0 and M1 are complete; M2 (feedback, learning, check runs, rate limits) is built. M3 is built: the statistics page (`/api/repositories/{id}/statistics`) and demo data (`demo.ps1`, in its own `quickpr-demo` Compose project). The API has `/health`, OpenAPI and a webhook endpoint that saves a review and queues a job on `review.requested` for pull request events and records repositories (with their installation ID) from `installation` and `installation_repositories` events, plus GitHub sign-in (`/api/auth/login`, `me`, `logout`), `/api/repositories`, which the web app lists by account with an install link (`/api/app/install-url`), per-repository settings (`/api/repositories/{id}/settings`: strictness, ignored paths, custom instructions) with a dashboard page, and live review progress: `/api/repositories/{id}/reviews` plus the `/hubs/reviews` SignalR hub, which relays the `review.progress` events the worker publishes to admins of each repository. Admins see a completed review's findings (`/api/repositories/{id}/reviews/{reviewId}`) and mark each helpful or not helpful (`/api/repositories/{id}/findings/{findingId}/feedback`), which later reviews use as examples. The worker consumes `review.requested` and runs the whole pipeline: `PullRequestFetcher` (GitHub App sign-in, stale checks, draft and bot checks, size limits), `ReviewAnalyzer` (chunking, similar past feedback, Ollama, strictness, saved findings), then posts one GitHub review with inline comments, or one comment explaining why a draft, bot or oversized pull request was skipped. A neutral check run follows each review. Milestones are in `docs/spec.md`; M1's smoke-test results are in `docs/development.md`.

## Stack

ASP.NET Core 11 API, .NET 11 worker, React 19 + TypeScript on Vite (npm), PostgreSQL 19 with pgvector, Redis 8.10, RabbitMQ 4.4 (`RabbitMQ.Client`, no MassTransit), SignalR, EF Core 11, Octokit.NET, Ollama (small Qwen model plus `nomic-embed-text`), Docker Compose. Anything outside the spec is out of scope for v1.

## Layout

| Path | Contents |
|---|---|
| `src/Domain` | Entities and their rules |
| `src/Application` | Command and query handlers, interfaces to external services |
| `src/Infrastructure` | PostgreSQL, Redis and RabbitMQ implementations |
| `src/Api` | Webhook intake, REST API, SignalR hub |
| `src/Worker` | Review job consumer |
| `web` | React dashboard (Dockerfile and nginx.conf included) |
| `tests/QuickPR.Tests` | xUnit tests against PostgreSQL, Redis and RabbitMQ containers (Docker required), grouped under `Features`, with fixtures in `Shared`. `Evaluation` measures review quality against a local Ollama and is skipped by default |
| `docs` | `spec.md`, `development.md` and `design` (the approved design language: read it before changing the look of the dashboard) |
| `.github` | CI, publish workflow, Dependabot, PR template |

Solution file: `QuickPR.slnx`. `Directory.Build.props` treats warnings as errors. `.editorconfig` governs C#, `oxlint` governs the web app.

## Commands

```sh
dotnet build
dotnet test
cd web && npm ci && npm run lint && npm run build
docker compose --env-file .env.example config -q
docker compose --env-file .env.example build api worker web
pwsh ./start.ps1
pwsh ./start.ps1 up --build
pwsh ./demo.ps1 <owner>/<repository>
```

The API applies EF Core migrations at startup, and the worker waits until none are pending before consuming jobs. Add one with `dotnet tool restore`, then `dotnet ef migrations add <Name> --project src/Infrastructure --output-dir Persistence/Migrations`.

With compose, the dashboard is on http://localhost:8080 and the RabbitMQ UI on http://localhost:15672.

## Architecture rules

- Clean Architecture: dependencies point inward. `Domain` depends on nothing, `Application` only on `Domain`, `Infrastructure` implements `Application` interfaces, and `Api` and `Worker` wire them together.
- Vertical slices: `Application`, `Infrastructure`, `Api` and `Worker` group code under `Features/<Feature>/<UseCase>`, with matching names across layers (`Features/Reviews/QueueReview`). `Domain` is grouped by entity. No `Commands`, `Handlers` or `Services` folders. One slice does not call another's handler.
- Code stays in its slice until a second use case needs it, then moves to the feature's `Shared` folder (such as `Features/Reviews/Shared`). Keep `Shared` small. Common technical code lives in `Infrastructure/Persistence`, `Messaging` and `GitHub`, and API-wide setup in `Api/Security`.
- CQRS: commands write and queries read, one handler each, one database, no mediator library.
- HTTP uses one controller per use case with a single `Handle` action, named `<UseCase>Controller`, with the full route on the action. They do not use `[ApiController]`, so error responses have empty bodies. Controllers and consumers only translate, call a handler and settle the result. Sign-in, sign-out and the current user are web session concerns with no handler. `/health` stays in `Program.cs`.
- Each feature registers its own services in `Infrastructure` (`<UseCase>Registration`). Shared setup is `AddSharedInfrastructure` and `AddGitHubApp`.
- Keep `Infrastructure` classes `internal` so controllers cannot use them directly. Public: registration, options, and `Messaging` (the worker's consumer uses it). Tests have `InternalsVisibleTo`.
- Queueing moves a review from `Pending` to `Queued` with a conditional update in `QueueReviewStore` (and in `PendingReviews` when the worker requeues reviews left `Pending` at startup), not through the entity, so it cannot overwrite a consumer's progress.
- The API only verifies, dedupes, queues and returns 202. Workers do everything slow. GitHub never waits on the LLM.
- Workers do not host SignalR. They publish progress to RabbitMQ and the API relays it.
- Consumers ack manually after saving, are idempotent, and drop stale jobs by checking the PR head SHA before posting.
- All LLM calls go through an `ILlmProvider` interface. Prompts are versioned files in the repo.
- Treat diff content and repo custom instructions as untrusted data. Sanitize before posting to GitHub.
- Redis holds nothing that cannot be rebuilt. PostgreSQL is the system of record.
- Requirement IDs (FR-n) from the spec go in PR descriptions.

## Repo and CI

- `main` is protected: the `backend`, `web` and `docker` checks must pass. Merged branches are deleted automatically on GitHub.
- Merging to `main` triggers `publish.yml`, which pushes images to `ghcr.io/l4aaa/quickpr-{api,worker,web}`. Compose uses their `latest` tags; `start.ps1` pulls them unless `--build` is given.
- Dependabot opens one grouped PR per ecosystem each week.

## Secrets

- Validate compose against `.env.example`, not `.env`.
- The GitHub App private key lives outside the repo. The smee.io channel URL is in `.env` only.

## Local webhooks

GitHub reaches the machine through a smee.io channel (see `docs/development.md`), forwarded to the API by the compose `smee` service. Compose mounts the private key read-only at `/run/secrets/github-app-key` in `api` and `worker`. `GitHubAppToken` reads it. Installation tokens and rate limits are kept in Redis.
