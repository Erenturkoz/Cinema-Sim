<#
.SYNOPSIS
    Hands one prompt file to a Codex worker that may edit this repository, and prints its final message.
.EXAMPLE
    powershell -File tools/codex-worker.ps1 -Model gpt-6.1-sol -PromptFile .superpowers/sdd/x/task-2-prompt.md
#>
param(
    [Parameter(Mandatory)][string]$Model,
    [Parameter(Mandatory)][string]$PromptFile,
    [switch]$Resume
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' + [Environment]::GetEnvironmentVariable('Path', 'User')
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)

$rules = @'
Standing rules: read CLAUDE.md and .claude/skills/unity-check/SKILL.md first. Write failing tests first, then the code.
You cannot start Unity here; the conductor runs Unity checks after you. You can run the core tests.
Do not run git commands that change anything, do not commit, do not start other agents, do not create .meta files.
Write the full report to the report path named below. Your final message: status (DONE, DONE_WITH_CONCERNS, BLOCKED,
NEEDS_CONTEXT), one-line test summary, concerns, report path. Nothing else.

'@
$prompt = (Get-Content $PromptFile -Raw -Encoding utf8)
if (-not $Resume) { $prompt = $rules + $prompt }

$out = Join-Path $env:TEMP "codex-$([guid]::NewGuid()).txt"
$log = [IO.Path]::ChangeExtension((Resolve-Path $PromptFile).Path, '.codex.log')
$codexArgs = @('exec', '--skip-git-repo-check', '--sandbox', 'workspace-write', '--color', 'never', '-m', $Model, '-C', $repo, '-o', $out)
if ($Resume) { $codexArgs += @('resume', '--last') }

Push-Location $repo
$ErrorActionPreference = 'Continue'
$prompt | & codex.cmd @codexArgs - *> $log
$code = $LASTEXITCODE
Pop-Location

if ($code -ne 0 -or -not (Test-Path $out)) {
    Write-Output "CODEX FAILED (exit $code)"
    Get-Content $log -Tail 20
    exit 1
}
Get-Content $out -Raw -Encoding utf8
Remove-Item $out
exit 0
