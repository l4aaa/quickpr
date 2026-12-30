param(
    [Parameter(Mandatory)][string]$Repository,
    [switch]$Build
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-Location $PSScriptRoot

$id = gh api "repos/$Repository" --jq .id

$env:COMPOSE_PROJECT_NAME = 'quickpr-demo'
try {
    docker compose down -v

    $options = $Build ? @('--build') : @()
    pwsh -NoProfile ./start.ps1 up -d @options

    $deadline = (Get-Date).AddMinutes(2)
    while ((Invoke-WebRequest http://localhost:8080/api/auth/me -SkipHttpErrorCheck).StatusCode -ne 401) {
        if ((Get-Date) -gt $deadline) {
            docker compose logs --tail 50 api
            Write-Error 'The API did not start.'
        }
        Start-Sleep -Seconds 1
    }

    Get-Content demo.sql -Raw |
        docker compose exec -T postgres sh -c 'psql -q -v ON_ERROR_STOP=1 -v repository_id="$1" -v repository="$2" -U "$POSTGRES_USER" -d "$POSTGRES_DB"' psql $id $Repository

    Write-Host "`nThe demo is ready: http://localhost:8080/repositories/$id"
    Write-Host "Open a pull request in $Repository to show a live review."
    Read-Host 'Press Enter to end the demo and wipe its data'
}
finally {
    docker compose down -v
    Remove-Item Env:COMPOSE_PROJECT_NAME
}
