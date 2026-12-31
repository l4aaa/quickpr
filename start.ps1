$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Find-EnvValue([string]$name) {
    $match = Select-String -Path .env -Pattern "^$name=(.+)$" | Select-Object -First 1
    if ($match) { $match.Matches[0].Groups[1].Value.Trim().Trim('"') }
}

function Get-EnvValue([string]$name) {
    $value = Find-EnvValue $name
    if (-not $value) { Write-Error "$name is not set in .env" }
    $value
}

[string[]]$command = if ($args) { $args } else { 'up' }

if ($command[0] -eq 'up') {
    Get-EnvValue GITHUB_APP_PRIVATE_KEY_PATH | Out-Null

    $remoteOllama = Find-EnvValue OLLAMA_BASE_URL
    if ($remoteOllama) { $env:OLLAMA_HOST = $remoteOllama }
    $ollama = $remoteOllama ? $remoteOllama.TrimEnd('/') : 'http://127.0.0.1:11434'

    try { Invoke-RestMethod "$ollama/api/version" -TimeoutSec 2 | Out-Null }
    catch { Write-Error "Ollama does not answer at $ollama. Install and start it first, see docs/development.md." }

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
