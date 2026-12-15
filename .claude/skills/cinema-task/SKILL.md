---
name: cinema-task
description: Use when executing, resuming or fixing a numbered task from a Cinema Simulator plan, or when handing any Cinema Simulator code work to Codex or a subagent.
---

# Cinema Task

The conductor's loop for one plan task. One writer at a time; the conductor commits.

`SDD` = the `superpowers:subagent-driven-development` skill folder. `WS` = the folder printed by `bash SDD/scripts/sdd-workspace PLAN`.

1. **Brief.** `git status` is clean. Note `BASE=$(git rev-parse HEAD)`. `bash SDD/scripts/task-brief PLAN N` prints the brief path.
2. **Dispatch.** Pick the worker from the table in `CLAUDE.md`. Write `WS/task-N-prompt.md` with: one line on where the task fits; brief path ("read first, use its exact values"); names from earlier tasks the brief lacks; your rulings on ambiguities; report path `WS/task-N-report.md`.
   - Codex: `powershell -NoProfile -ExecutionPolicy Bypass -File tools/codex-worker.ps1 -Model gpt-6.1-sol -PromptFile <prompt>` in the background. It adds the standing rules itself.
   - Claude: `cinema-implementer` agent with the same prompt file.
3. **Check.** Read the diff stat, then run the tests yourself with `unity-check`. A worker's "passing" is a claim. Codex cannot start Unity, so its Unity code is unproven until this step.
4. **Failures.** Send the exact output back to the same worker: `-Resume` for Codex, `SendMessage` for an agent.
5. **Commit** with the plan's message, `.meta` files included.
6. **Review.** `bash SDD/scripts/review-package PLAN BASE HEAD` prints the diff path. Give `cinema-reviewer` the brief, report and diff paths. Critical or Important findings go back to step 4, then get a re-review of the fix only.
7. **Ledger.** Append to `WS/progress.md`: `Task N: complete (commits a..b, worker, review result)`, plus any `Ruling:` lines.

Anything only a person can judge (feel, look, fun) goes to the developer as numbered play-test steps, never reported as verified.
