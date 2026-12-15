---
name: playtest-build
description: Use when the developer should play Cinema Simulator, asks for a build, an exe or "oynayabileceğim sürüm", or when a plan step calls for a play test by a person.
---

# Playtest Build

1. Everything to be played is committed and both test suites pass (`unity-check`).
2. `powershell -NoProfile -ExecutionPolicy Bypass -File tools/playtest-build.ps1` (10 minute timeout). It builds, starts the game without a window for 20 s and fails on errors. Pass: `PLAYTEST READY: <path>`. Exit 3: the developer still has the game open; ask them to close it.
3. Hand it over in Turkish, in this order:
   - the start command in a `powershell` block: `& "C:\Users\erenn\Claude\Cinema Simulator\Game\Builds\Windows\CinemaSimulator.exe"`
   - controls as a table (WASD, Shift, E, left click, G, Esc, plus F when used)
   - what to do, as numbered steps, only for what is new since the last play test
   - what is still missing, so they do not report it as a bug
   - three to five questions about feel (too long, too far, unclear, boring, fun), never "does it work?"
4. The smoke run proves only that the game starts. Say that look, sound, mouse feel and fun are unverified until the developer answers.
5. Do not run Unity while they play; it slows their game and locks the build folder.
6. Put their answers in the ledger as `Playtest N:` lines. Number changes go to `GameConfig`; anything bigger becomes a task.
