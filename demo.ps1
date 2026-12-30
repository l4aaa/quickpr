param(
    [Parameter(Mandatory)][string]$Repository,
    [switch]$Build
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-Location $PSScriptRoot

$id = gh api "repos/$Repository" --jq .id

$env:COMPOSE_PROJECT_NAME = 'quickpr-demo'
if ($Build) { docker compose build api web }
else { docker compose pull api web }
docker compose up -d web

$deadline = (Get-Date).AddMinutes(2)
while ((Invoke-WebRequest http://localhost:8080/api/auth/me -SkipHttpErrorCheck).StatusCode -ne 401) {
    if ((Get-Date) -gt $deadline) { Write-Error 'The API did not start. See: docker compose -p quickpr-demo logs api' }
    Start-Sleep -Seconds 1
}

Get-Content demo.sql -Raw |
    docker compose exec -T postgres sh -c 'psql -q -v ON_ERROR_STOP=1 -v repository_id="$1" -v repository="$2" -U "$POSTGRES_USER" -d "$POSTGRES_DB"' psql $id $Repository

Write-Output "Demo data is ready: http://localhost:8080/repositories/$id"
Write-Output 'Remove it with: docker compose -p quickpr-demo down -v'
