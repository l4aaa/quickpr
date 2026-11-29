$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Test-NvidiaGpu {
    if (-not (Get-Command nvidia-smi -ErrorAction Ignore)) { return $false }
    nvidia-smi -L | Out-Null
    $LASTEXITCODE -eq 0
}

function Test-ArcGpu {
    [bool](Get-CimInstance Win32_VideoController | Where-Object Name -Match '\bArc\b')
}

function Test-HostOllama {
    try { [bool](Invoke-RestMethod http://127.0.0.1:11434/api/version -TimeoutSec 2) }
    catch { $false }
}

$files = @('-f', 'docker-compose.yml')

if (Test-NvidiaGpu) {
    Write-Host 'Ollama: NVIDIA GPU, in Docker'
    $files += '-f', 'docker-compose.nvidia.yml'
}
elseif (-not (Test-ArcGpu)) {
    Write-Host 'Ollama: CPU, in Docker'
}
elseif (Test-HostOllama) {
    Write-Host 'Ollama: Intel Arc, using Ollama on Windows'
    $files += '-f', 'docker-compose.host-ollama.yml'
}
else {
    Write-Warning 'Intel Arc found but Ollama is not running on Windows (see docs/development.md). Using CPU in Docker.'
}

[string[]]$command = if ($args) { $args } else { 'up' }

if ($command[0] -eq 'up' -and $command -notcontains '--build') {
    docker compose @files pull api worker web
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

docker compose @files @command
exit $LASTEXITCODE
