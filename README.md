# QuickPR

Reviews every pull request on a local LLM and learns from developer feedback. A GitHub App plus a web dashboard: each opened or updated PR is reviewed by a small local model through Ollama, which posts line-level comments and improves from the feedback developers give on them.

See [docs/spec.md](docs/spec.md) for the specification and [docs/development.md](docs/development.md) for machine setup, the GitHub App and local webhooks. The dashboard's design language is in [docs/design](docs/design/README.md).

## Stack

ASP.NET Core 11 API, .NET 11 workers, React 19 + Vite, PostgreSQL 19 with pgvector, Redis 8.10, RabbitMQ 4.4, Ollama.

## Prerequisites

- .NET SDK 11
- Node 26 and npm
- Docker Desktop (WSL2 backend)
- [Ollama](https://ollama.com/download), installed and running (`winget install Ollama.Ollama`). It uses an NVIDIA GPU, an Intel Arc GPU (see [docs/development.md](docs/development.md)) or the CPU.

## Getting started

```sh
cp .env.example .env
pwsh ./start.ps1
```

`start.ps1` checks that Ollama is running (here or [on another machine](docs/development.md#ollama-on-another-machine)), pulls the review and embedding models named in `.env` if Ollama doesn't have them yet, pulls the images published from `main` (`ghcr.io/l4aaa/quickpr-{api,worker,web}:latest`) and runs `docker compose up`. Arguments replace `up`, for example `pwsh ./start.ps1 up -d` or `pwsh ./start.ps1 down`. To run your own changes, build the images from your checkout with `pwsh ./start.ps1 up --build`; the next start without `--build` pulls the published images again. Plain `docker compose up` also works once Ollama is running with both models pulled.

The dashboard is served on http://localhost:8080 and the RabbitMQ management UI on http://localhost:15672.

To look around without waiting for reviews, start a separate stack with [sample data](docs/development.md#demo-data): `pwsh ./demo.ps1 <owner>/<repository>`.

Run the tests (Docker must be running) and the web dev server:

```sh
dotnet test
cd web && npm ci && npm run dev
```

## Layout

| Path | Contents |
|---|---|
| `src/Domain` | Entities and their rules |
| `src/Application` | Command and query handlers |
| `src/Infrastructure` | PostgreSQL, Redis and RabbitMQ |
| `src/Api` | Webhook intake, REST API, SignalR |
| `src/Worker` | Review job consumer |
| `web` | React dashboard |
| `tests` | .NET tests |
| `docs` | Specification, setup guide and smoke-test results |
