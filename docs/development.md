# Development setup

## Machine

- .NET SDK 11 (pinned in `global.json`), Node 26 with npm, Docker Desktop with the WSL2 backend.
- Ollama, installed on the machine and left running (`winget install Ollama.Ollama`; installers for macOS and Linux are on ollama.com). The containers reach it at `host.docker.internal:11434`, which Docker Desktop provides. `start.ps1` stops if Ollama doesn't answer and pulls the models it is missing. Ollama uses an NVIDIA GPU through CUDA, otherwise the CPU. `ollama ps` shows whether a loaded model is on the GPU.
  - **Intel Arc and other integrated GPUs:** Ollama can skip them (0.40.19 skipped an Arc 130V). To use one, set the Windows user environment variable `OLLAMA_IGPU_ENABLE` to `1`, then quit and reopen Ollama. It then runs on the GPU through Vulkan.
- Cap WSL memory so Postgres, Redis, RabbitMQ and the .NET services fit (Ollama runs outside WSL). Create `%USERPROFILE%\.wslconfig`, then run `wsl --shutdown`:

```ini
[wsl2]
memory=10GB
```

- Keeping the repo in the WSL filesystem (not `/mnt/c`) is faster. Working from Windows paths also works.

## Environment variables

Copy `.env.example` to `.env`. `.env` is gitignored and must never be committed.

| Variable | Meaning |
|---|---|
| `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_DB` | Postgres credentials, local only |
| `RABBITMQ_DEFAULT_USER`, `RABBITMQ_DEFAULT_PASS` | RabbitMQ credentials, local only |
| `OLLAMA_REVIEW_MODEL` | Review model tag, `qwen3.5:4b` (see Review model below) |
| `OLLAMA_EMBED_MODEL` | Embedding model, `nomic-embed-text` (768 dimensions) |
| `GITHUB_APP_ID` | App ID from the GitHub App settings page |
| `GITHUB_APP_PRIVATE_KEY_PATH` | Path to the downloaded `.pem`, kept outside the repo. Compose mounts it read-only into `api` and `worker` |
| `GITHUB_WEBHOOK_SECRET` | Secret entered in the app's webhook settings |
| `GITHUB_CLIENT_ID`, `GITHUB_CLIENT_SECRET` | OAuth credentials of the app, used for sign-in |
| `SMEE_URL` | Your smee.io channel URL, see below |
| `OLLAMA_BASE_URL` | Optional: address of Ollama on another machine, see below. Without it, Ollama on this machine is used |

## Ollama on another machine

Reviews can use the GPU of another machine, such as a desktop, while the stack runs on this one.

On the machine with the GPU (Windows):

1. Install Ollama, set the Windows user environment variable `OLLAMA_HOST` to `0.0.0.0`, then quit and reopen Ollama. Without it, Ollama only answers its own machine.
2. Open port 11434 to this machine only, from an administrator PowerShell. If Windows already has an inbound rule for Ollama, for example from its network access prompt, remove or disable that rule, because it can allow other addresses too.

```powershell
New-NetFirewallRule -DisplayName "Ollama for QuickPR" -Direction Inbound -Protocol TCP -LocalPort 11434 -RemoteAddress <address of the machine running QuickPR> -Action Allow
```

On this machine, set `OLLAMA_BASE_URL=http://<address of the GPU machine>:11434` and run `start.ps1`, which checks that address and pulls missing models there. The worker uses the same address. This machine still needs the `ollama` command, but not a running Ollama or the models.

Ollama has no login and diffs travel unencrypted, so use this only on a network you trust and never forward the port to the internet. Keep the GPU machine awake and its address fixed: reviews fail after their retries while it can't be reached.

## Review model

`qwen3.5:4b` is the review model. Tried with Ollama 0.40.19 on an Arc 130V, using JSON schema output, thinking off, an 8k context and one to three runs of each case:

- On a 14-line diff it returned valid JSON and found two of three planted bugs. Warm runs took about 21 seconds on CPU and 14 on the GPU.
- On a chunk of about 2,100 tokens without a findings limit, a GPU run hit a 1,500-token output cap and returned truncated JSON. With at most five findings, two GPU runs returned valid JSON in 25 to 30 seconds. A CPU test without an output cap or findings limit did not finish in 10 minutes.
- Some findings were wrong. Review quality is not a goal, but M1 must limit both output length and the number of findings, and validate the JSON.

The worker logs each Ollama answer's `done_reason` and its prompt and output token counts. An answer cut off at the 1,500-token output limit (`done_reason: length`) is retried and then counted as a part of the diff that could not be reviewed, which the review summary states.

## Registering the GitHub App

GitHub, Settings, Developer settings, GitHub Apps, New GitHub App.

- **Name:** globally unique, for example `quickpr-<your-login>`.
- **Homepage URL:** the repository URL.
- **Logo:** upload `docs/assets/quickpr-logo.png` under **Display information** once the app exists, with `#1d1f27` as the badge background color. Without it, reviews show the owner's avatar. The dashboard icon, `web/public/favicon.svg`, is the same drawing in a circle.
- **Callback URL:** `http://localhost:8080/api/auth/callback`.
- **Request user authorization (OAuth) during installation:** unchecked. The dashboard signs users in itself, and GitHub ignores the Setup URL when this is checked.
- **Setup URL:** `http://localhost:8080/github/setup`, with **Redirect on update** checked. GitHub returns there after an install and after any change to repository access. The page tells the dashboard to reload its repositories and closes its window.
- **Webhook:** active, URL is the smee channel, secret is a random value you generate (`GITHUB_WEBHOOK_SECRET`). The API rejects deliveries signed with any other secret (401, `Rejected webhook with an invalid signature`), so after changing it on either side, change it on the other too.
- **Repository permissions:** Pull requests read and write, Contents read, Checks write. Metadata read is automatic.
- **Events:** Pull request. `installation` and `installation_repositories` are delivered automatically.
- **Where can this be installed:** only on this account.

Afterwards: note the App ID, the Client ID, generate a client secret, generate a private key (downloads a `.pem`), then install the app on a test repository.

## Local webhooks with smee.io

GitHub can only reach a public URL, so smee.io forwards deliveries to localhost.

1. Open https://smee.io and start a new channel. The URL is permanent. Put it in `.env` as `SMEE_URL`. Anyone with the URL can read its payloads, so use a test repository and do not commit it.
2. Use the same URL as the GitHub App's webhook URL.
3. Start the stack. Its `smee` service forwards the channel to the API, so it runs whenever the stack does. Without `SMEE_URL` it logs that webhooks are not forwarded and exits. Check it with `pwsh ./start.ps1 logs smee`, which shows `Connected` once it is forwarding.

smee.io parses each delivery and writes the JSON again, so the API does not get the exact bytes GitHub signed. Accents and emoji sent as UTF-8 survive this. A control character, such as a terminal color code in a pull request description, may not: Octokit's tests expect GitHub to write `\u001B`, smee writes `\u001b`, and the API then rejects the signature. Removing the character fixes later deliveries (#69).

While the stack is up, anything posted to the channel reaches the API, which only acts on deliveries signed with `GITHUB_WEBHOOK_SECRET`. Deliveries are not queued while the stack is down. The smee channel page and the Advanced tab of the GitHub App's settings show recent deliveries and can replay them.

## Not wired yet

- `dotnet run --project src/Api` needs reachable PostgreSQL, Redis and RabbitMQ (`ConnectionStrings__Postgres`, `__Redis`, `__RabbitMq`) and `GitHub__WebhookSecret`, `GitHub__ClientId`, `GitHub__ClientSecret`, `GitHub__AppId` and `GitHub__PrivateKeyPath`. Compose does not publish those ports.

## Review jobs

The consumer takes one job at a time from `review.requested` and acknowledges it after the result is saved. A failed job waits a minute in `review.retry` and returns to `review.requested`, for at most three attempts. After the last attempt, or if the message is malformed, it goes to `review.dead`. If the worker cannot publish the job to `review.retry`, it fails the review right away instead of running it again; if it cannot publish to `review.dead`, it logs the job and drops it. To replay a dead job, move it back to `review.requested` in the RabbitMQ UI. If RabbitMQ closes the worker's channel or connection, the worker stops with an error and Compose restarts it (`restart: unless-stopped`); its unacknowledged job is redelivered. When the worker starts, it queues again every review still `Pending`, such as one whose webhook failed while RabbitMQ was down.

### GitHub rate limits

When GitHub limits an installation (403 or 429), the worker stores that in Redis as `github-rate-limit:<installation id>` until the limit is over: for `retry-after`, else until `x-ratelimit-reset`, else for a minute. Until then it sends GitHub nothing for that installation.

- The job waits in `review.retry` like a failed one, but the attempt does not count. It is tried again every minute, so it continues within about a minute after the limit ends. All jobs wait equally long because RabbitMQ only releases expired messages from the front of a queue.
- The review stays `Running` in the dashboard and its check run stays in progress.
- A review limited after the model has run but before it is posted runs the model again.
- This covers the worker. The dashboard's calls with a user's own token are not covered.

## Fetching pull requests

The worker side signs in as the GitHub App (`GitHub__AppId` and the mounted key) and caches each installation token in Redis until shortly before it expires. A review is marked `Skipped`, with a reason, if the pull request is closed, has a newer commit, is a draft, was opened by a bot, changes more than 20 files or 800 lines, or has no patch to review. The API queues draft and bot pull requests like any other, so the worker can explain the skip. Removed files count toward the file limit but not the line limit. Files without a patch count toward both but are not reviewed. The worker requests at most 21 files from GitHub, one more than the limit, in a single call.

## Analyzing changes

Each file's patch is rendered with new-file line numbers and split into chunks of at most 6,000 characters, never mixing files. Lines over 1,000 characters are left out. Each chunk is sent to Ollama with the prompt in `Features/Reviews/ProcessReview/Analyzing/Prompts` (a changed prompt gets a new file name) and a JSON schema, an 8k context, at most 5 findings and 1,500 output tokens.

- A finding is kept only if its line was added and its quote matches that line. This checks the location, not whether the finding is true.
- Repeated findings on the same line are merged, keeping the most severe one, then findings are ranked by severity and capped at 10.
- A chunk with an unusable response, an Ollama error or a timeout (3 minutes) is tried twice, then skipped. If no chunk works, the attempt fails and the job is retried.
- At most 25 chunks are reviewed per pull request, and no new chunk is started after 20 minutes, so a job stays well under RabbitMQ's 30-minute consumer timeout. Chunks left out by either limit are counted in the review summary.

With `qwen3.5:4b` on an Arc 130V and `review-v1.md`, no chunk failed and no finding was rejected. A 14-line sample (three runs, 5 to 29 seconds) found one of three planted bugs, on the correct line, each time. Merged pull requests of 125 and 317 changed lines took 39 and 23 seconds (one run each); none of their 9 findings was judged a real bug, and several false ones were rated high.

## Posting reviews

Each review is posted as one GitHub pull request review with the `COMMENT` event, so posting it needs only the Pull requests read and write permission. The summary says how many findings there are, how much of the diff could not be reviewed and how many findings were dropped or left out. Each finding becomes an inline comment on its line in the new file (`line` and `side: RIGHT`; Octokit only supports diff positions, so this request goes through Octokit's connection directly).

- The summary carries a hidden marker, `<!-- quickpr-review:<review id> -->`. Before analyzing, the worker looks for it among the pull request's reviews and does not post again if it is there, so a crash after posting cannot duplicate a review.
- A finding is left out if a completed review of the same pull request already has a finding on the same file and line text (FR-8). The line number is not compared, because it moves when lines are added above it. So a problem on a new line is also left out if an identical line in that file already has a finding from an earlier review.
- The head commit is checked again right before posting; a newer commit or a closed pull request skips the review.
- If GitHub rejects the inline comments (422), the same review is posted without them and lists the findings in its body.
- Model text is untrusted. Messages are Markdown-escaped and mentions and `#` references are broken with a word joiner, so a comment cannot notify anyone, link, embed images or change formatting. A suggestion becomes a one-click `suggestion` block only if it is a single line of code that reuses most of the original line's words and does not end with a period; it keeps the line's indentation. Otherwise it is shown as plain text.
- A review skipped because the pull request was closed or a draft, or one that failed, is queued again when a new event arrives for the same commit, such as `ready_for_review`.

## Check runs

Each review has a check run named QuickPR on its commit (FR-16). It is in progress while the worker reviews and always ends as `neutral`, so it never blocks a merge. Its text says how many findings there are, why the review was skipped, or that it failed.

- The check run carries the review ID. A retry or a restarted worker continues the open one, and a commit that is reviewed again later gets a new one.
- It needs the Checks write permission. Without it, or if GitHub fails on a check call, the review goes on and the worker logs `Could not update the check run`.
- A review whose worker stopped stays in progress until a worker runs it again.

## Skip comments

A pull request skipped as a draft, as opened by a bot, or for changing more than 20 files or 800 lines gets one comment that says why and what to do (FR-18). The comment starts with a hidden marker, `<!-- quickpr-skip:<reason> -->`, and the worker does not post it again if a comment with the same marker is already on the pull request. So each reason is explained at most once per pull request, whatever the number of commits, events or retries. Closed, outdated and empty pull requests get no comment.

## Repository settings

Each repository in the dashboard has a Settings page (FR-9), backed by `GET` and `PUT /api/repositories/{id}/settings`. Only users with admin rights on the repository can read or change them; the API checks with the user's own GitHub token (`GET /repositories/{id}`) and returns 403 otherwise. A repository without saved settings uses normal strictness, no ignored paths and no instructions.

- **Strictness:** relaxed keeps high-severity findings, normal keeps medium and high, strict keeps all. Findings below it are dropped before they are saved.
- **Ignored paths:** at most 50 globs, matched case-sensitively with `Microsoft.Extensions.FileSystemGlobbing` (`*` within a folder, `**` across folders). Ignored files are not reviewed and do not count toward the size limits. With any pattern set, the worker requests up to 100 files instead of 21, and a full page of 100 is still too many files.
- **Custom instructions:** at most 2,000 characters, sent to the model before each chunk inside `<repository-notes>`. `review-v3.md` tells the model they are untrusted hints that cannot change its rules.

Settings are read when a review runs, so a change applies to the next commit, not to a review in progress.

## Live progress

Each repository's page in the dashboard (`/repositories/{id}`) lists its 50 newest reviews from `GET /api/repositories/{id}/reviews` and updates them live (FR-11).

- The API, the worker and the startup requeue publish every status change (queued, running with parts done out of planned, completed, skipped, failed) to the `review.progress` fanout exchange, with the review's repository. Events are best effort: not persisted or confirmed, and a failed publish is only logged.
- The API reads the exchange on its own exclusive queue and relays each event to the SignalR group of its repository on `/hubs/reviews`. The worker never hosts SignalR.
- The dashboard joins a group by calling `Watch(repositoryId)`, which checks admin rights with the user's GitHub token, like the settings API. Events for other repositories never reach the user. Admin rights are checked when a connection starts watching, so a user who loses them keeps receiving events until they reconnect.
- After connecting or reconnecting, the page reloads the list, so events missed while offline only delay an update.

## Feedback on findings

The findings count of a completed review in the dashboard opens its findings (`GET /api/repositories/{id}/reviews/{reviewId}`). Each has **Helpful** and **Not helpful** buttons and an optional reason of at most 500 characters, saved with `PUT /api/repositories/{id}/findings/{findingId}/feedback` (FR-12).

- Feedback is stored per finding and GitHub user. Giving it again replaces it, and changing the vote clears the reason. The dashboard shows only your own.
- Both endpoints check admin rights with the user's GitHub token, like the settings API, and return 404 for a review that is not completed or belongs to another repository. Findings of an unfinished review can still be replaced by a retry, so they take no feedback.

### Statistics

Each repository has a Statistics page (FR-14), backed by `GET /api/repositories/{id}/statistics`, with the same admin check. It covers the current week and the 11 before it. Weeks start on Monday, in UTC, and a review counts in the week it finished.

- Per week: completed, skipped and failed reviews, the average duration of completed ones, and the helpful and not helpful votes on their findings. For the whole period: findings of completed reviews by category and severity.
- Votes have no date of their own, so they count in the week of the review they are about. The chart shows whether later reviews got better, not when people voted.
- Every user's vote counts, so a finding with two votes counts twice.
- A finished review that is run again moves to the week it finishes in.

### Learning from feedback

Reviews use past feedback as examples (FR-13). Before a review, the worker embeds findings that have feedback but no vector yet (at most 100, newest first) with `OLLAMA_EMBED_MODEL` and stores them in `FindingEmbeddings`. For each chunk it adds up to three of the nearest findings to the prompt, inside `<past-feedback>`, with their line of code, message, vote and one reason.

- Feedback from all connected repositories is used (a spec decision), so a line of code from one repository can appear in the prompt for another.
- The majority vote of a finding counts, and a tie leaves it out.
- Examples are untrusted: each text is cut to 200 characters on one line, and the fence tags are removed from it.
- The distance limit of 0.45 filters little, because related and unrelated code are both often 0.3 to 0.45 apart.
- If embedding fails, the review runs without examples and the worker logs a warning.
- The vectors have 768 dimensions. After changing `OLLAMA_EMBED_MODEL`, empty `FindingEmbeddings`, so that all vectors come from the same model.

## Demo

`demo.ps1` starts the whole app with sample reviews, findings, votes and settings, ready to review real pull requests next to them:

```sh
pwsh ./demo.ps1 <owner>/<repository>
```

Keep the window open during the demo. Press Enter there to end it, which removes the demo's containers and data. Ctrl+C does the same. Every run starts from the same clean state, also when the last window was closed without ending the demo.

- Name a repository you administer and have installed the App on. The dashboard asks GitHub what you may see, so the sample data has to belong to a real repository. The script looks up its ID with the GitHub CLI (`gh`), which must be signed in.
- It needs the same setup as `start.ps1`, including Ollama and `SMEE_URL`. Stop the normal stack first (`pwsh ./start.ps1 down`), because both use the same ports.
- The data lives in its own Compose project, `quickpr-demo`, with its own volumes, so real reviews are never mixed in or wiped.
- To show a live review, open a pull request in any repository the App is installed on. Its comments are real and stay on GitHub after the demo, so close the pull request yourself. Open a new one for each demo: after a wipe, QuickPR no longer knows what it posted and comments again.
- Live reviews in the named repository use the sample settings (strict, and `docs/` is ignored), and the sample votes can serve as examples.
- Sign in again for each demo, because the session keys are wiped too.
- `-Build` builds the images from your checkout instead of pulling them.
- Links on sample reviews lead to made-up pull requests and files, so they may not exist on GitHub.

## Sign-in

Open http://localhost:8080 and sign in. The dashboard lists the repositories where the app is installed and you are an admin, grouped by account. The API does not start without `GITHUB_CLIENT_ID`, `GITHUB_CLIENT_SECRET` and `GITHUB_APP_ID`.

## Adding repositories

Granting the app access to a repository happens on GitHub, so the dashboard sends you there (FR-2).

- **Add repositories** opens the app's install page in a popup. The API reads its address once from `GET /app`, signed in as the app (`GET /api/app/install-url`).
- **Manage on GitHub**, next to each account, opens that installation's settings in a popup, to add or remove repositories.
- After you save, GitHub sends the popup to the Setup URL, `/github/setup`. That page tells the dashboard over a same-origin `BroadcastChannel` and closes itself. The dashboard reloads the list, says that access was updated and highlights new repositories. It also reloads when its tab regains focus, in case the popup was closed some other way. The setup page ignores the `installation_id` GitHub adds, so a forged link can only trigger a reload.

GitHub also sends `installation` and `installation_repositories` webhooks (FR-3). For a new installation or added repositories, the API saves each repository with the installation's ID, which the worker uses to sign in for that repository. Removed repositories and deleted installations are kept in the database, because their reviews and findings refer to them.

## Sessions

The session lasts as long as GitHub's user token (8 hours by default). The keys that encrypt the cookie are kept in the `api-keys` volume. The cookie is `Secure`, which Chrome, Edge and Firefox accept on `http://localhost`; Safari may not.

## CI and images

- `ci.yml` runs on every PR and push to `main`: backend build and test (with containers), web lint and build, compose validation and image builds. The `backend`, `web` and `docker` checks must pass before merging.
- `publish.yml` runs on pushes to `main` and `v*` tags and pushes `ghcr.io/l4aaa/quickpr-{api,worker,web}`, tagged by commit SHA, semver and `latest`. The images are public. `docker-compose.yml` names the `latest` images, so `start.ps1` runs what CI built from `main`; `pwsh ./start.ps1 up --build` replaces them locally with images built from the checkout.

## Review evaluation

`tests/QuickPR.Tests/Evaluation` measures how well the model reviews code. Its 18 cases are diff files: 8 with one planted bug, 4 clean ones, 2 real merged changes from this repository, and the 4 playground samples with 13 planted bugs. Each planted bug is a line at the top of its file, `bug <path>:<lines> /<pattern>/ <description>`. It counts as found when a finding is on one of those lines and its message matches the pattern, so the right line with the wrong reason counts as false, like every other finding. A finding in the clean and real changes always counts as false, without a claim that those changes are perfect.

The runner sends the cases through `ReviewAnalyzer` to a local Ollama. It is skipped unless `QUICKPR_EVALUATION_OLLAMA_URL` is set, and never uses the Compose stack or GitHub. One pass takes 2 to 4 minutes on an Arc 130V. `QUICKPR_EVALUATION_CASES` limits it to cases whose name contains a text, such as `playground`.

```powershell
$env:QUICKPR_EVALUATION_OLLAMA_URL = 'http://127.0.0.1:11434'
dotnet test --filter "FullyQualifiedName~ReviewEvaluation" --logger "console;verbosity=detailed"
```

Answers vary between passes, so compare several passes before keeping a change.

Results on 30 December 2026, `qwen3.5:4b` on Ollama 0.40.26, Arc 130V, strict settings:

| Configuration | Pass | Bugs found (of 21) | False findings | Rated high |
|---|---|---|---|---|
| `review-v2.md` | 1 | 7 | 17 | 7 |
| | 2 | 9 | 15 | 3 |
| | 3 | 11 | 17 | 7 |
| Names the exact failure before the message and severity | 1 | 7 | 11 | 3 |
| | 2 | 9 | 12 | 3 |

- **Naming the failure** cut false findings by about a quarter, but it missed the out-of-bounds loop in `playground-format` in both passes, which `review-v2.md` found in all three. It is not in use, because it was not shown to find planted bugs as well as before.
- **Thinking mode** looked best on the small cases: one pass over the 8 planted, 4 clean and 1 real change found 7 of 8 bugs with 1 false finding, at about 25 seconds per chunk. It is not in use, because a large playground chunk took 2 min 40 s and another request ran past the worker's 3-minute limit. It is worth another try on a faster GPU (#81).
- **Severity rules and a worked example** in the prompt found fewer bugs in a single screening pass and were dropped.

The thinking, severity and example passes used a prototype that sent the same requests, not the runner.

### Effect of past feedback

The examples were 36 findings from the `review-v2.md` passes, marked helpful when they named a planted bug (10) and not helpful otherwise (26). Each case only got examples from other cases. Both rows use `review-v3.md` (in use), with the same prototype:

| Configuration | Pass | Bugs found (of 21) | False findings | Rated high |
|---|---|---|---|---|
| No examples | 1 | 8 | 10 | 1 |
| | 2 | 7 | 10 | 3 |
| Up to three examples, distance at most 0.45 | 1 | 8 | 6 | 3 |
| | 2 | 10 | 7 | 5 |

- With examples there were fewer false findings and no fewer bugs found, but more of the false findings were rated high. Two passes are little evidence, and the votes were made from the evaluation cases, not by developers.
- A limit of 0.30 gave examples to only 2 of 32 chunks in one pass (8 found, 8 false).
- With feedback on the same code allowed too, at 0.30, one pass found 9 with 10 false, so feedback on a finding does not reliably stop it from coming back.
- The runner sends no examples, so it measures the prompt and model alone.

## Smoke tests

M1's smoke-test set is five pull requests in the private `l4aaa/quickpr-playground` repository, each on its own `sample/*` branch with planted bugs. Run them one at a time, so each time measures one review and no queue.

Results on 8 December 2026, images from `main` at `d264373`, `qwen3.5:4b` with `review-v2.md` on Ollama 0.40.21, 100% on an Arc 130V GPU. Times run from the webhook reaching the API to the review or comment appearing on GitHub.

| Pull request | Sample | Result | Time |
|---|---|---|---|
| #2 `sample/order-totals` | Python, 14 lines, 3 planted bugs | Reviewed. Found the SQL injection. | 12 s |
| #3 `sample/ts-cache-limiter` | TypeScript, 105 lines in 2 files, 4 planted bugs | Reviewed. Found the off-by-one limit, and the inverted TTL check on the right line with the wrong reason. One noise comment. | 9 s |
| #4 `sample/go-inventory` | Go, 245 lines in 5 files, 4 planted bugs | Reviewed. Found none. One false finding. 4 of 5 chunks came back empty. | 8 s |
| #5 `sample/seed-data` | SQL, 902 lines | Skipped with the "more than 800 lines" comment. | 4 s |
| #6 `sample/js-format`, opened as a draft | JavaScript, 19 lines, 2 planted bugs | Skipped with the draft comment, then reviewed after "Ready for review". Found the `=` in a condition. | 3 s, then 7 s |

- Every review is far inside the spec's 5-minute goal. Every Ollama call ended with `done_reason: stop`, with prompts of 331 to 1,418 tokens and at most 194 output tokens.
- FR-8: a new commit on #2 that left line 5 unchanged was reviewed in 6 seconds without posting the SQL-injection finding again. Repeats are found in Postgres, so a wiped database posts earlier findings once more.
- Quality: 3 of 13 planted bugs clearly found, 1 partly, and 2 false or noise comments. The details are on #31. The spec does not make review quality a goal.

Problems found: #68 (the summary says "no problems" when findings were left out, and uses plurals for 1), #69 (smee re-serializes bodies, so non-ASCII deliveries may fail the signature check) and #70 (the compose check fails with newer Compose).
