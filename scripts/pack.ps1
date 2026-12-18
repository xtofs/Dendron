# Builds the Dendron package into artifacts/feed: one Dendron.dll per host, then the package.
# Runs on any system with the .NET SDK: pwsh scripts/pack.ps1 [-Version 0.1.3]
param([string]$Version = '0.1.3')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
$art = Join-Path $root 'artifacts'
Remove-Item $art -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory $art | Out-Null

function Run($command) {
    Write-Host "> $command"
    Invoke-Expression $command
    if ($LASTEXITCODE -ne 0) { throw "failed: $command" }
}

foreach ($host_ in 'macos', 'windows') {
    # A separate obj folder per host, so one build does not overwrite the other's files.
    Run "dotnet build src/Dendron -c Release -v q -p:DendronHost=$host_ -p:IntermediateOutputPath=obj/pack-$host_/ -o '$art/$host_'"
}
# Both hosts expose the same public API, so either reference assembly does.
New-Item -ItemType Directory "$art/ref" | Out-Null
Copy-Item 'src/Dendron/obj/pack-macos/ref/Dendron.dll' "$art/ref/Dendron.dll"

Run "dotnet pack packaging -c Release -v q -p:Version=$Version -o '$art/feed'"
Get-ChildItem "$art/feed"
