<#
.SYNOPSIS
Starts Neon Sisters for the booth: full screen, and again after every crash. Hold Esc in the game to stop it.

.DESCRIPTION
Builds the game and lets Godot read the pictures and sounds, then runs it. The game itself starts the hand tracker.
Works from any folder. Notes what happened in data\booth.log.

.EXAMPLE
.\run_booth.ps1

.EXAMPLE
.\run_booth.ps1 -Windowed --calm --quality=low
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    # The Godot 4.3 .NET program. Without it: $env:GODOT4, a folder "godot" beside this script, then C:\Godot_v4.3-*.
    [string]$Godot = $env:GODOT4,
    [switch]$Windowed,
    # Skips building and reading the files, for a quick start when nothing has changed.
    [switch]$Quick,
    # Everything else is handed to the game, for example --calm --quality=low.
    [Parameter(ValueFromRemainingArguments)]
    [string[]]$GameArguments = @()
)

$ErrorActionPreference = 'Stop'
$quitExitCode = 10
$here = $PSScriptRoot
$logFolder = Join-Path $here 'data'
$log = Join-Path $logFolder 'booth.log'
if (-not (Test-Path -LiteralPath $logFolder)) { New-Item -ItemType Directory -Path $logFolder | Out-Null }

function Write-Note([string]$Text) {
    $line = '{0:yyyy-MM-dd HH:mm:ss}  {1}' -f (Get-Date), $Text
    Write-Host $line
    Add-Content -LiteralPath $log -Value $line -Encoding UTF8
}

function Find-Godot {
    if ($Godot -and -not (Test-Path -LiteralPath $Godot -PathType Leaf)) { throw "There is no Godot program at '$Godot'." }

    $places = @(
        $Godot
        Join-Path $here 'godot\Godot_v4.3-stable_mono_win64.exe'
        Join-Path $here 'godot\Godot_v4.3-stable_mono_win64\Godot_v4.3-stable_mono_win64.exe'
        'C:\Godot_v4.3-stable_mono_win64\Godot_v4.3-stable_mono_win64.exe'
        'C:\Godot_v4.3-stable_mono_win64\Godot_v4.3-stable_mono_win64\Godot_v4.3-stable_mono_win64.exe'
    )
    foreach ($place in $places) {
        if ($place -and (Test-Path -LiteralPath $place -PathType Leaf)) { return (Resolve-Path -LiteralPath $place).Path }
    }

    throw 'Godot 4.3 .NET was not found. Give its place: .\run_booth.ps1 -Godot D:\tools\Godot_v4.3-stable_mono_win64.exe'
}

# Starts a program, waits for it and returns its exit code. Quotes the arguments, so folders may have spaces.
function Invoke-AndWait([string]$Program, [string[]]$Arguments, [switch]$Hidden) {
    $quoted = $Arguments | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } }
    $style = if ($Hidden) { 'Hidden' } else { 'Normal' }
    $process = Start-Process -FilePath $Program -ArgumentList $quoted -WorkingDirectory $here -WindowStyle $style -PassThru
    # Reading the handle now keeps the exit code after the end.
    $null = $process.Handle
    $process.WaitForExit()
    return $process.ExitCode
}

$program = Find-Godot
if (-not (Test-Path -LiteralPath (Join-Path $here 'gesture\.venv\Scripts\python.exe'))) {
    Write-Note 'No hand tracker here yet: run gesture\setup_gesture.ps1 once with internet. Until then only the mouse works.'
}

if (-not $Quick) {
    Write-Note 'Building...'
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'The .NET 8 SDK is not installed. Get it from https://dotnet.microsoft.com/download/dotnet/8.0' }

    & dotnet build (Join-Path $here 'NeonSisters.csproj') --nologo -v quiet
    if ($LASTEXITCODE -ne 0) { throw 'The game could not be built. The lines above say why.' }

    # The first reading of a fresh copy does not know the fonts yet, the second one does.
    $rounds = if (Test-Path -LiteralPath (Join-Path $here '.godot\imported')) { 1 } else { 2 }
    for ($round = 0; $round -lt $rounds; $round++) {
        Write-Note 'Reading pictures and sounds...'
        $null = Invoke-AndWait $program @('--headless', '--path', $here, '--import') -Hidden
    }
}

$arguments = @('--path', $here)
if (-not $Windowed) { $arguments += '--fullscreen' }
if ($GameArguments.Count -gt 0) { $arguments += '--'; $arguments += $GameArguments }

$quickCrashes = 0
while ($true) {
    Write-Note 'Game started.'
    $started = Get-Date
    $code = Invoke-AndWait $program $arguments
    if ($code -eq $quitExitCode) {
        Write-Note 'Game closed with Esc. Good night.'
        break
    }

    $seconds = ((Get-Date) - $started).TotalSeconds
    $quickCrashes = if ($seconds -lt 20) { $quickCrashes + 1 } else { 0 }
    # Something is really wrong when it keeps ending at once: give the machine time instead of flashing windows.
    $pause = if ($quickCrashes -ge 3) { 15 } else { 1 }
    Write-Note ('Game ended by itself after {0:0} s (code {1}). Starting again in {2} s; Ctrl+C here stops it.' -f $seconds, $code, $pause)
    Start-Sleep -Seconds $pause
}
