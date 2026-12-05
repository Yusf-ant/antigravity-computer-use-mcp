# Build script for Antigravity Computer Use MCP (Zero external dependencies - uses built-in Windows .NET Framework 4.0 csc.exe)
$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$dist = Join-Path $root "dist"
New-Item -ItemType Directory -Force -Path $dist | Out-Null

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"

if (-not (Test-Path $csc)) {
    throw "Windows .NET Framework 4.0 C# compiler not found at: $csc"
}

Write-Host "[1/2] Compiling WindowsComputerUseMcp.exe..." -ForegroundColor Cyan
$mcpExe = Join-Path $dist "WindowsComputerUseMcp.exe"
$mcpCs  = Join-Path $root "src\WindowsComputerUseMcp.cs"
& $csc /nologo /optimize+ /out:$mcpExe `
    /r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Web.Extensions.dll,"$wpf\UIAutomationClient.dll","$wpf\UIAutomationTypes.dll","$wpf\WindowsBase.dll" `
    $mcpCs
if ($LASTEXITCODE -ne 0) { throw "Failed to compile WindowsComputerUseMcp.cs" }

Write-Host "[2/2] Compiling AntigravityOverlay.exe..." -ForegroundColor Cyan
$ovExe = Join-Path $dist "AntigravityOverlay.exe"
$ovCs  = Join-Path $root "src\overlay\AntigravityOverlay.cs"
& $csc /nologo /optimize+ /target:winexe /out:$ovExe `
    /r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Web.Extensions.dll `
    $ovCs
if ($LASTEXITCODE -ne 0) { throw "Failed to compile AntigravityOverlay.cs" }

$cursorSrc = Join-Path $root "src\overlay\gemini_cursor.png"
if (Test-Path $cursorSrc) {
    Copy-Item $cursorSrc (Join-Path $dist "gemini_cursor.png") -Force
}

Write-Host "Build complete! Outputs in: $dist" -ForegroundColor Green
