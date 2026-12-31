# QuickPR

A second look at every pull request, by a small language model on your own machine.

QuickPR is a GitHub App with a web dashboard. It reviews each new or updated pull request, comments on the lines that look wrong, and uses developers' feedback as examples in later reviews. Your code is not sent to an AI service: the model runs locally through [Ollama](https://ollama.com).

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/screenshots/findings-dark.png">
  <img alt="A review in the dashboard: an SQL injection and a division by zero, each with the line of code, an explanation and buttons to mark it helpful or not" src="docs/assets/screenshots/findings-light.png">
</picture>

<sub>All screenshots show made-up sample data.</sub>

## How it works

1. You open a pull request or push to it, and GitHub tells QuickPR.
2. QuickPR splits the change into small parts, and the model looks for bugs, security, performance and maintainability problems in each one.
3. Findings that do not match a changed line are dropped. The rest are ranked, and at most 10 are posted as comments in one GitHub review.
4. You mark findings as helpful or not in the dashboard. Later reviews of similar code get them as examples.

It never blocks a merge, and it does not repeat a comment on a line that has not changed. Drafts, pull requests from bots and very large ones are skipped, with a comment that says why.

## Dashboard

Follow reviews live:

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/screenshots/reviews-dark.png">
  <img alt="The reviews of a repository: one is running, others are completed, skipped or failed" src="docs/assets/screenshots/reviews-light.png">
</picture>

See how reviews are going, and whether findings are getting more helpful:

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/screenshots/statistics-dark.png">
  <img alt="Statistics of a repository: completed reviews, average duration, votes, and charts per week" src="docs/assets/screenshots/statistics-light.png">
</picture>

Each repository also has settings for strictness, ignored paths and custom instructions.

## How good are the reviews?

Useful as a second look, not as a replacement for a reviewer. In [an evaluation](docs/development.md#review-evaluation) with 21 planted bugs, the current prompt with `qwen3.5:4b` found 7 to 10 of them per pass, with 6 to 10 false findings. Small pull requests took under 30 seconds on a laptop with an Intel Arc 130V. Running a language model locally was the goal of this project, and review quality was not, so a bigger model may do better.

## Stack

ASP.NET Core 11 API, .NET 11 workers, React 19 + Vite, PostgreSQL 19 with pgvector, Redis 8.10, RabbitMQ 4.4, Ollama.

## Prerequisites

- .NET SDK 11
- Node 26 and npm
- Docker Desktop (WSL2 backend)
- [Ollama](https://ollama.com/download), installed and running (`winget install Ollama.Ollama`). It uses an NVIDIA GPU, an Intel Arc GPU (see [docs/development.md](docs/development.md)) or the CPU.

## Getting started

[Register the GitHub App](docs/development.md#registering-the-github-app) first. After the first command, fill in the [settings](docs/development.md#environment-variables), then start the app.

```sh
cp .env.example .env
pwsh ./start.ps1
```

`start.ps1` checks that Ollama is running (here or [on another machine](docs/development.md#ollama-on-another-machine)), pulls the review and embedding models named in `.env` if Ollama doesn't have them yet, pulls the images published from `main` (`ghcr.io/l4aaa/quickpr-{api,worker,web}:latest`) and runs `docker compose up`. Arguments replace `up`, for example `pwsh ./start.ps1 up -d` or `pwsh ./start.ps1 down`. To run your own changes, build the images from your checkout with `pwsh ./start.ps1 up --build`; the next start without `--build` pulls the published images again. Plain `docker compose up` also works once Ollama is running with both models pulled.

The dashboard is served on http://localhost:8080 and the RabbitMQ management UI on http://localhost:15672.

### Demo

```sh
pwsh ./demo.ps1 <owner>/<repository>
```

This starts a separate copy of the app with sample data, ready to review real pull requests too. Press Enter to end it and wipe its data. See [Demo](docs/development.md#demo) for what it needs.

### Development


Run the tests (Docker must be running) and the web dev server:

```sh
dotnet test
cd web && npm ci && npm run dev
```

## Documentation

- [Specification](docs/spec.md): goals, requirements and decisions
- [Development setup](docs/development.md): the machine, the GitHub App, local webhooks, and how each part works
- [Design language](docs/design/README.md): colours, type and components, with the reasons for them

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

## License

[MIT](LICENSE)
