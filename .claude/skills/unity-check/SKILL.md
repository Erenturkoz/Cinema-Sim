---
name: unity-check
description: Use when running tests, regenerating the scene, applying project settings or building in the Cinema Simulator project, or when a Unity batch command fails, hangs or reports no test results.
---

# Unity Check

Run from the repository root. Prefix: `powershell -NoProfile -ExecutionPolicy Bypass -File`

| Need | Command | Pass |
|---|---|---|
| Core rules only (seconds, no Unity) | `dotnet test tools/core-tests --nologo -v q` | `Başarılı!` / `Passed!`, exit 0 |
| EditMode tests in Unity (~30 s) | `<prefix> tools/run-tests.ps1` | `failed=0`, exit 0 |
| PlayMode tests | `<prefix> tools/run-tests.ps1 -Platform PlayMode` | `failed=0`, exit 0 |
| One class or test | add `-Filter "Cinema.Tests.PlayMode.PlayerTests"` | same |
| Run an editor method | `<prefix> tools/unity.ps1 -Method Cinema.Editor.ProjectSetup.Run` | `OK: ...`, exit 0 |
| Editor method that must render (screenshots) | add `-Graphics` | same |

**Order:** changed only `Scripts/Core` → core tests while iterating, then EditMode once. Changed a scene builder → run the builder before PlayMode tests. Give Unity commands a 10 minute timeout.

## When it fails

| Symptom | Cause and action |
|---|---|
| `Unity Editor is open` (exit 3) | The developer has the project open. Ask them to close it; do not stop their process. |
| `No test results produced` | Compile error; the script prints the `error CS` lines. Full log in `Game/Logs/`. |
| `total=0` | Filter matched nothing, or the test assembly was not compiled. This is a failure, not a pass. |
| Core tests pass, Unity fails to compile | `Cinema.Core` used an API outside .NET Standard 2.1 / C# 9. |
| PlayMode test hangs | A wait without a limit. Every wait loop needs a time limit that fails the test. |

Log lines starting with `[Cinema]` are echoed by `unity.ps1`; use that prefix in editor methods.
