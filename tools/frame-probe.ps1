<#
.SYNOPSIS
    Measures the frame rate of the built game at 1920x1080 with 30 customers. Opens a window for about two minutes.
.EXAMPLE
    powershell -File tools/frame-probe.ps1
#>
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $repo 'Game\Builds\Windows\CinemaSimulator.exe'
$result = Join-Path $repo 'Game\Logs\frame-probe.txt'
$log = Join-Path $repo 'Game\Logs\frame-probe.log'
if (Get-Process CinemaSimulator -ErrorAction SilentlyContinue) { Write-Host 'The game is running. Close it first (Oyunu kapat).'; exit 3 }
Remove-Item $result -ErrorAction SilentlyContinue
$game = Start-Process $exe -PassThru -ArgumentList '-screen-fullscreen', '0', '-screen-width', '1920', '-screen-height', '1080',
    '-logFile', "`"$log`"", '-frameProbe', "`"$result`""
if (-not $game.WaitForExit(300000)) { Stop-Process -Id $game.Id -Force -Confirm:$false; Write-Host 'PROBE TIMED OUT'; exit 1 }
if (-not (Test-Path $result)) { Write-Host "PROBE FAILED, see $log"; exit 1 }
Get-Content $result
exit 0
