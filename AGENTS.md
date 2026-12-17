# MyTimer — Agent Instructions

Compact always-on-top Windows interval timer (.NET 8 / WPF) with zero external NuGet dependencies.

## Verification loop

Run `.\scripts\verify.ps1` after every code change. A change is done only when `MyTimer.sln` builds with zero warnings/errors and every test in `MyTimer.Tests` passes.

- Full solution build (`MyTimer.App` targets `net8.0-windows`) reads the Windows Registry via MSBuild; run `scripts/verify.ps1` outside the sandbox if MSBuild reports registry access denied.
- Compiled `tests\MyTimer.Tests\bin\Release\net8.0\MyTimer.Tests.exe` runs standalone without registry or network access.

## Architecture boundary

- Put all state transitions, config validation, WAV synthesis, and JSON persistence in `src/MyTimer.Core` as pure, headless C# with zero WPF or Win32 dependencies.
- Keep `src/MyTimer.App` as a thin WPF UI and `winmm.dll` audio playback shell.
- Keep the project zero-dependency (BCL + `Microsoft.WindowsDesktop.App` only) so builds stay offline-capable and fast.

## Non-obvious invariants

- **Always-on-top**: `MainWindow` keeps `Topmost = WindowState != WindowState.Minimized` so the timer floats above all apps and yields cleanly when minimized.
- **Countdown timing**: `WorkoutTimerEngine.Tick(int elapsedMilliseconds)` steps on whole-second boundaries and emits 3-2-1 cues only when `DisplayedSeconds` strictly decreases, preventing skipped ticks and avoiding collisions with `WorkoutStart` / `RestStart` on short intervals.
- **Audio memory safety**: `SoundPlayerService` pre-generates and pins WAV buffers with `GCHandle` for `winmm.dll` `PlaySound(SND_MEMORY | SND_ASYNC)` and releases every handle in `Dispose()`.
- **Settings writes**: `SettingsStore.Save` writes to a sibling temp file and atomically replaces `settings.json`; keep all schema additions backward-compatible with default values.

## Context pointers

- Read [docs/architecture.md](docs/architecture.md) when adding timer phases, sound cues, settings fields, or changing WPF window behavior.
- Read [docs/testing.md](docs/testing.md) when adding or debugging tests in `tests/MyTimer.Tests`.
