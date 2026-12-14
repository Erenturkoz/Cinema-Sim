<#
.SYNOPSIS
    Runs one static editor method in Unity batch mode. Exit code 1 on failure.
.EXAMPLE
    powershell -File tools/unity.ps1 -Method Cinema.Editor.ProjectSetup.Run
#>
param(
    [Parameter(Mandatory)][string]$Method,
    [string[]]$ExtraArgs = @(),
    [switch]$Graphics
)

$ErrorActionPreference = 'Stop'
$project = Join-Path (Split-Path -Parent $PSScriptRoot) 'Game'
$version = (Select-String -Path (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -Pattern '^m_EditorVersion:\s*(\S+)').Matches[0].Groups[1].Value
$unity = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"

$open = Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'" |
    Where-Object { $_.CommandLine -and $_.CommandLine -notmatch '-batchmode' -and $_.CommandLine -like '*Cinema Simulator*' }
if ($open) { Write-Host 'Unity Editor is open on this project. Close it first.'; exit 3 }

$logs = Join-Path $project 'Logs'
New-Item -ItemType Directory -Force $logs | Out-Null
$log = Join-Path $logs "$Method.log"
$unityArgs = @('-batchmode', '-quit', '-projectPath', "`"$project`"", '-executeMethod', $Method, '-logFile', "`"$log`"")
if (-not $Graphics) { $unityArgs += '-nographics' }
$unityArgs += $ExtraArgs | ForEach-Object { if ($_ -match '\s') { "`"$_`"" } else { $_ } }
$proc = Start-Process -FilePath $unity -ArgumentList $unityArgs -Wait -PassThru -NoNewWindow

if ($proc.ExitCode -ne 0) {
    Write-Host "FAILED: $Method (exit $($proc.ExitCode))"
    Select-String -Path $log -Pattern 'error CS\d+|Exception|\[Cinema\]' | Select-Object -First 20 | ForEach-Object { $_.Line }
    Write-Host "Full log: $log"
    exit 1
}
Select-String -Path $log -Pattern '\[Cinema\]' | ForEach-Object { $_.Line }
Write-Host "OK: $Method"
exit 0
