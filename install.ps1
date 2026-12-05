# One-command installer for Antigravity Computer Use MCP on Windows
$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
& (Join-Path $root "build.ps1")

$mcpExe = Join-Path $root "dist\WindowsComputerUseMcp.exe"
$configDir  = Join-Path $env:USERPROFILE ".gemini\config"
$configPath = Join-Path $configDir "mcp_config.json"

New-Item -ItemType Directory -Force -Path $configDir | Out-Null

$configObj = $null
if (Test-Path $configPath) {
    $raw = Get-Content -Path $configPath -Raw -Encoding UTF8
    if (-not [string]::IsNullOrWhiteSpace($raw)) {
        $configObj = $raw | ConvertFrom-Json
    }
}

if ($null -eq $configObj) {
    $configObj = [PSCustomObject]@{ mcpServers = [PSCustomObject]@{} }
}
if ($null -eq $configObj.mcpServers) {
    $configObj | Add-Member -NotePropertyName "mcpServers" -NotePropertyValue ([PSCustomObject]@{}) -Force
}

$serverEntry = [PSCustomObject]@{
    command = $mcpExe
    args    = @()
}

$configObj.mcpServers | Add-Member -NotePropertyName "windows-computer-use" -NotePropertyValue $serverEntry -Force

$jsonOut = $configObj | ConvertTo-Json -Depth 10
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText($configPath, $jsonOut, $utf8NoBom)

Write-Host ""
Write-Host "Installed 'windows-computer-use' into: $configPath" -ForegroundColor Green
Write-Host "Executable: $mcpExe" -ForegroundColor Gray
Write-Host ""
Write-Host "Next step: Restart Google Antigravity (or refresh MCP Servers in Skills & Customizations)." -ForegroundColor Yellow
