$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Get-EnvValue([string]$name) {
    $match = Select-String -Path .env -Pattern "^$name=(.+)$" | Select-Object -First 1
    if (-not $match) { Write-Error "$name is not set in .env" }
    $match.Matches[0].Groups[1].Value.Trim().Trim('"')
}

[string[]]$command = if ($args) { $args } else { 'up' }

if ($command[0] -eq 'up') {
    try { Invoke-RestMethod http://127.0.0.1:11434/api/version -TimeoutSec 2 | Out-Null }
    catch { Write-Error 'Ollama is not running. Install and start it first, see docs/development.md.' }

    foreach ($model in (Get-EnvValue OLLAMA_REVIEW_MODEL), (Get-EnvValue OLLAMA_EMBED_MODEL)) {
        ollama show $model *> $null
        if ($LASTEXITCODE -ne 0) {
            ollama pull $model
            if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
        }
    }

    if ($command -notcontains '--build') {
        docker compose pull api worker web
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
}

docker compose @command
exit $LASTEXITCODE
