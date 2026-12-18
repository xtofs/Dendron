# Packs Dendron and builds tests/Packaging/Consumer against the package, as an outside developer
# would: one package reference, no conditions. Runs its self-test and shows what a build and a
# publish contain. pwsh scripts/check-package.ps1 [-Publish osx-arm64, win-x64]
param(
    [string[]]$Publish = @('osx-arm64', 'win-x64'),
    [string]$Version = '0.1.2',
    [switch]$NoRun # build and publish only; for a machine with no window system, such as a Linux runner
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$version = $Version
$consumer = Join-Path $root 'tests/Packaging/Consumer'

function Run($command) {
    Write-Host "> $command"
    Invoke-Expression $command
    if ($LASTEXITCODE -ne 0) { throw "failed: $command" }
}
function ListFiles($dir) {
    Get-ChildItem $dir -Recurse -File | Where-Object { $_.Extension -in '.dll' -and $_.Name -notlike 'System.*' } |
        ForEach-Object { '  ' + $_.FullName.Substring($dir.Length + 1) }
}

& "$PSScriptRoot/pack.ps1" -Version $version
# NuGet keeps restored packages by id and version, so a rebuilt package must not be taken from there.
$cached = Join-Path (Join-Path $HOME '.nuget/packages') "dendron/$version"
Remove-Item $cached -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item "$consumer/bin", "$consumer/obj" -Recurse -Force -ErrorAction SilentlyContinue

Run "dotnet build '$consumer' -c Release -v q --disable-build-servers -p:DendronVersion=$version"
Write-Host "plain build, assemblies:"
ListFiles "$consumer/bin/Release/net10.0"
if (-not $NoRun) { Run "dotnet '$consumer/bin/Release/net10.0/Consumer.dll' --selftest" }

foreach ($rid in $Publish) {
    $out = "$consumer/publish-$rid"
    Remove-Item $out -Recurse -Force -ErrorAction SilentlyContinue
    Run "dotnet publish '$consumer' -c Release -r $rid --no-self-contained -v q --disable-build-servers -p:DendronVersion=$version -o '$out'"
    Write-Host "publish -r ${rid}:"
    ListFiles $out
}
