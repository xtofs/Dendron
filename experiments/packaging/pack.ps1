# Builds both package layouts into ./feed. Run from anywhere: pwsh experiments/packaging/pack.ps1
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$feed = Join-Path $PSScriptRoot 'feed'
Remove-Item $feed -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory $feed | Out-Null

function Run($command) {
    Write-Host "> $command"
    Invoke-Expression $command
    if ($LASTEXITCODE -ne 0) { throw "failed: $command" }
}

# Layout B: Dendron.Core + facade, and the two existing host assemblies.
Run 'dotnet build ../../src/Dendron.Core -c Release -v q'
Run 'dotnet build ../../src/Dendron.WkWebView -c Release -v q'
Run 'dotnet build ../../src/Dendron.WebView2 -c Release -v q'
Run 'dotnet build LayoutB/Facade -c Release -v q'
Run "dotnet pack LayoutB/Pack -c Release -o '$feed' -v q"

# Layout A: one assembly built per operating system; the reference assembly comes from the macOS build.
Run 'dotnet build LayoutA/osx -c Release -v q'
Run 'dotnet build LayoutA/win -c Release -v q'
Run "dotnet pack LayoutA/Pack -c Release -o '$feed' -v q"

Get-ChildItem $feed
