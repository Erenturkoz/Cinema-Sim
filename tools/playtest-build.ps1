<#
.SYNOPSIS
    Builds the Windows version, starts it once without a window and fails on any error in its log.
.EXAMPLE
    powershell -File tools/playtest-build.ps1
#>
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $repo 'Game\Builds\Windows\CinemaSimulator.exe'
$log = Join-Path $repo 'Game\Logs\player-smoke.log'

if (Get-Process CinemaSimulator -ErrorAction SilentlyContinue) {
    Write-Host 'The game is running. Close it first (Oyunu kapat).'
    exit 3
}
powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'unity.ps1') -Method Cinema.Editor.BuildScript.BuildWindows
if ($LASTEXITCODE -ne 0) { exit 1 }

Remove-Item $log -ErrorAction SilentlyContinue
$game = Start-Process $exe -ArgumentList '-batchmode', '-nographics', '-logFile', "`"$log`"" -PassThru
Start-Sleep -Seconds 20
$alive = -not $game.HasExited
if ($alive) { Stop-Process -Id $game.Id -Force -Confirm:$false }

$errors = Select-String -Path $log -Pattern 'Exception|NullReference|^Error|Crash!!!' | Select-Object -First 10
if (-not $alive -or $errors) {
    Write-Host "SMOKE FAILED (still running after 20 s: $alive)"
    $errors | ForEach-Object { $_.Line }
    exit 1
}
Write-Host "PLAYTEST READY: $exe"
exit 0
