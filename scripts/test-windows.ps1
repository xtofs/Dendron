<#
.SYNOPSIS
  Runs the checks that need Windows and records the outcome in test-results/windows.txt.

.DESCRIPTION
  Builds the solution (Release), runs the unit tests, each demo's self-test and the diagram editor's timings,
  writes everything to test-results/windows.txt, including whether the machine is on battery, then commits that one file and pushes it.
  Keep the windows that open visible, and leave the mouse and keyboard alone while it runs.

.PARAMETER SkipMeasure
  Leave out the timings, which take the longest.

.PARAMETER NoPush
  Write the file only; do not commit or push.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File scripts\test-windows.ps1
#>
param(
    [switch]$SkipMeasure,
    [switch]$NoPush
)

# Works with Windows PowerShell 5.1 and PowerShell 7.
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$relative = 'test-results/windows.txt'
$report = New-Object System.Collections.Generic.List[string]
$failed = New-Object System.Collections.Generic.List[string]

function Add-Lines($lines) {
    foreach ($line in $lines) {
        # The file is pushed, so keep user names and local folders out of it.
        $clean = "$line".Replace($root, '<repo>')
        if ($env:USERPROFILE) { $clean = $clean.Replace($env:USERPROFILE, '<home>') }
        $report.Add($clean)
        Write-Host $clean
    }
}

# Runs a demo with a time limit, so that a window that hangs cannot hang the script.
function Invoke-Demo($name, $option, $seconds, $dll = $null) {
    Add-Lines @('', "## $name $option")

    if (-not $dll) { $dll = Join-Path $root "samples/Dendron.$name/bin/Release/net10.0/Dendron.$name.dll" }
    $out = [IO.Path]::GetTempFileName()
    $err = [IO.Path]::GetTempFileName()
    $process = Start-Process dotnet -ArgumentList "`"$dll`"", $option -NoNewWindow -PassThru `
        -RedirectStandardOutput $out -RedirectStandardError $err
    $null = $process.Handle # without this, ExitCode can come back empty

    if ($process.WaitForExit($seconds * 1000)) {
        $result = "exit code $($process.ExitCode)"
        if ($process.ExitCode -ne 0) { $failed.Add("$name $option") }
    }
    else {
        $process.Kill()
        $process.WaitForExit()
        $result = "stopped after $seconds seconds"
        $failed.Add("$name $option")
    }

    Add-Lines (Get-Content $out)
    Add-Lines (Get-Content $err)
    Add-Lines @($result)
    Remove-Item $out, $err
}

# Timings depend on it: on battery Windows limits the processor.
function Get-PowerState {
    try {
        $battery = @(Get-CimInstance Win32_Battery -ErrorAction Stop)
        $plan = (powercfg /getactivescheme 2>$null) -replace '^.*\(([^)]*)\).*$', '$1'
        if ($battery.Count -eq 0) { $source = 'no battery' }
        elseif ($battery[0].BatteryStatus -eq 1) { $source = "on battery ($($battery[0].EstimatedChargeRemaining)%), timings will be slower" }
        else { $source = "on power ($($battery[0].EstimatedChargeRemaining)%)" }
        return "power: $source, plan $plan"
    }
    catch { return 'power: unknown' }
}

$commit = git rev-parse --short HEAD
$branch = git rev-parse --abbrev-ref HEAD
$changed = @(git status --porcelain | Where-Object { $_ -notlike "*$relative" -and $_ -notlike '*test-results/' })

Add-Lines @(
    "# Windows test run, $(Get-Date -Format 'yyyy-MM-dd HH:mm')",
    "commit $commit on $branch, $($changed.Count) uncommitted change(s)",
    "$([Environment]::OSVersion.VersionString), $env:PROCESSOR_ARCHITECTURE, .NET SDK $(dotnet --version)",
    (Get-PowerState)
)

Add-Lines @('', '## build')
$build = dotnet build Dendron.sln -c Release --nologo 2>&1 | ForEach-Object { "$_" }
if ($LASTEXITCODE -eq 0) {
    Add-Lines ($build | Select-String -Pattern 'Warning\(s\)|Error\(s\)|: warning ' | ForEach-Object { $_.Line.Trim() })

    Add-Lines @('', '## unit tests')
    $tests = dotnet test tests/Dendron.Core.Tests -c Release --no-build --nologo 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -ne 0) { $failed.Add('unit tests'); Add-Lines $tests }
    else { Add-Lines ($tests | Select-String -Pattern 'Passed!' | ForEach-Object { $_.Line.Trim() -replace ' - [^ ]+\.dll.*$', '' }) }

    foreach ($demo in 'CounterDemo', 'SvgChessDemo', 'DiagramDemo') {
        Invoke-Demo $demo '--selftest' 90
    }

    # Packaging spike (experiments/packaging): one small app through each package layout.
    Add-Lines @('', '## packaging spike: build the packages')
    $pack = & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'experiments/packaging/pack.ps1') 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -ne 0) { $failed.Add('packaging spike: pack'); Add-Lines ($pack | Select-Object -Last 20) }
    else {
        Add-Lines @('packed: Dendron.SpikeA, Dendron.SpikeB')
        foreach ($layout in 'A', 'B') {
            $project = Join-Path $root "experiments/packaging/Consumer$layout"
            $built = dotnet build $project -c Release --nologo 2>&1 | ForEach-Object { "$_" }
            if ($LASTEXITCODE -ne 0) { $failed.Add("packaging spike: build $layout"); Add-Lines ($built | Select-Object -Last 10); continue }

            $out = Join-Path $project 'bin/Release/net10.0'
            Add-Lines @("layout $layout, plain build, files under runtimes/:") 
            Add-Lines (Get-ChildItem (Join-Path $out 'runtimes') -Recurse -Filter *.dll | ForEach-Object { '  ' + $_.FullName.Substring($out.Length + 1) })
            Invoke-Demo "Consumer$layout" '--selftest' 60 (Join-Path $out "Consumer$layout.dll")

            $published = Join-Path $project 'publish-win-x64'
            dotnet publish $project -c Release -r win-x64 --self-contained false -o $published --nologo 2>&1 | Out-Null
            Add-Lines @("layout $layout, publish -r win-x64:")
            Add-Lines (Get-ChildItem $published -Recurse -Filter *.dll | ForEach-Object { '  ' + $_.FullName.Substring($published.Length + 1) })
        }
    }

    if (-not $SkipMeasure) { Invoke-Demo 'DiagramDemo' '--measure' 240 }
}
else {
    Add-Lines $build
    $failed.Add('build')
}

Add-Lines @('')
if ($failed.Count -eq 0) { Add-Lines @('RESULT: passed') }
else { Add-Lines @("RESULT: FAILED: $($failed -join ', ')") }

New-Item -ItemType Directory -Force (Split-Path $relative) | Out-Null
Set-Content -Path $relative -Value $report -Encoding utf8
Write-Host "`nWritten to $relative"

if (-not $NoPush) {
    # Only the result file is committed, whatever else is staged or changed.
    git add -- $relative
    git commit -q -m "Record a Windows test run of $commit" -- $relative
    if ($LASTEXITCODE -eq 0) { git pull -q --rebase --autostash }
    if ($LASTEXITCODE -eq 0) { git push -q }
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Could not commit and push the result; see the git message above."
        exit 2
    }
    Write-Host "Committed and pushed."
}

if ($failed.Count -gt 0) { exit 1 }
