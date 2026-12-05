# One-line remote installer for Antigravity Computer Use MCP (no Git, Python, or Node.js required)
# Usage: irm https://raw.githubusercontent.com/Yusf-ant/antigravity-computer-use-mcp/main/setup.ps1 | iex
$ErrorActionPreference = "Stop"

$repoZipUrl = "https://github.com/Yusf-ant/antigravity-computer-use-mcp/archive/refs/heads/main.zip"
$installBase = Join-Path $env:USERPROFILE ".gemini\antigravity\mcp-servers"
$targetDir   = Join-Path $installBase "antigravity-computer-use-mcp"
$tmpZip      = Join-Path $env:TEMP "antigravity-computer-use-mcp.zip"
$tmpExtract  = Join-Path $env:TEMP "antigravity-computer-use-mcp-extract"

Write-Host "=== Antigravity Computer Use MCP Installer ===" -ForegroundColor Cyan
Write-Host "[1/3] Downloading latest release from GitHub..." -ForegroundColor Cyan

[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
Invoke-WebRequest -Uri $repoZipUrl -OutFile $tmpZip -UseBasicParsing

if (Test-Path $tmpExtract) { Remove-Item $tmpExtract -Recurse -Force }
Expand-Archive -Path $tmpZip -DestinationPath $tmpExtract -Force

$extractedRoot = Join-Path $tmpExtract "antigravity-computer-use-mcp-main"
if (-not (Test-Path $extractedRoot)) {
    throw "Unexpected archive structure inside $tmpZip"
}

Write-Host "[2/3] Installing files to $targetDir..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $installBase | Out-Null
if (Test-Path $targetDir) {
    # Keep dist/ safe if an older exe is running, overwrite source & scripts cleanly
    Copy-Item -Path "$extractedRoot\*" -Destination $targetDir -Recurse -Force
} else {
    Move-Item -Path $extractedRoot -Destination $targetDir
}

Remove-Item $tmpZip -ErrorAction SilentlyContinue
Remove-Item $tmpExtract -Recurse -Force -ErrorAction SilentlyContinue

Write-Host "[3/3] Compiling natively & registering in Antigravity..." -ForegroundColor Cyan
powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $targetDir "install.ps1")
