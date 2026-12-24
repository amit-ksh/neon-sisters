# Runs Rider's code inspections (JetBrains InspectCode, same engine as the IDE) over the solution.
# Exit code 0 = nothing found, 1 = findings (listed), 2 = the inspection itself failed.
# Needs: dotnet tool restore   (once per machine) and a finished `dotnet build NeonSisters.sln`.
param([ValidateSet('ERROR', 'WARNING', 'SUGGESTION', 'HINT')][string]$Severity = 'SUGGESTION')

$root = Split-Path -Parent $PSScriptRoot
$report = Join-Path ([IO.Path]::GetTempPath()) 'neon-sisters-inspect.txt'
Remove-Item $report -ErrorAction Ignore

Push-Location $root
try {
    # InspectCode cannot load the workload resolver of a plain SDK install; the project does not use workloads.
    $env:MSBuildEnableWorkloadResolver = 'false'
    $sdk = (dotnet --version)
    $log = dotnet jb inspectcode NeonSisters.sln --severity=$Severity --format=Text --output=$report --no-swea --no-build --dotnetcoresdk=$sdk 2>&1
}
finally {
    Remove-Item Env:MSBuildEnableWorkloadResolver -ErrorAction Ignore
    Pop-Location
}

if (-not (Test-Path $report)) {
    $log | Select-Object -Last 15 | ForEach-Object { Write-Output "$_" }
    Write-Output 'Inspection failed: no report was written.'
    exit 2
}

# Pure files are linked into the test project as well, so the same finding can be listed twice.
$findings = @(Get-Content $report | Where-Object { $_ -match '^\s+\S.*:\d+ ' } | ForEach-Object { $_.Trim() } | Select-Object -Unique)
$findings | ForEach-Object { Write-Output $_ }
Write-Output "Rider inspections ($Severity and above): $($findings.Count) finding(s)."
exit ($findings.Count -gt 0 ? 1 : 0)
