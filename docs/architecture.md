# Architecture Reference

Consult this reference when changing timer phases, sound cues, settings persistence, or WPF window mechanics.

## Layer responsibilities

| Project | Target | Responsibility |
| --- | --- | --- |
| `src/MyTimer.Core` | `net8.0` | `WorkoutTimerEngine`, `TimerConfig`/`TimerPreset`/`AppSettings`, `SoundSynthesizer`, `SettingsStore`. Pure logic, deterministic, headless. |
| `src/MyTimer.App` | `net8.0-windows` (WPF) | Compact floating `MainWindow`, `DispatcherTimer` + `Stopwatch` driver, `SoundPlayerService` (`winmm.dll`). |
| `tests/MyTimer.Tests` | `net8.0` | Zero-dependency test runner exercising `MyTimer.Core`. |

## Timer state machine (`WorkoutTimerEngine`)

Phases: `Idle -> Exercise -> (Rest -> Exercise)* -> Completed`.

- `DisplayedSeconds` uses `Math.Ceiling(RemainingMilliseconds / 1000.0)` so each second displays for its full 1000ms window and `0` corresponds exclusively to phase completion.
- `Tick(elapsedMilliseconds)` loops to the next whole-second boundary (`remaining % 1000`, or `1000` when aligned) so large frame deltas still emit every 3-2-1 cue and phase transition in order.
- Countdown cues (`ExerciseCountdown`, `RestCountdown`) fire only when `DisplayedSeconds` strictly decreases into `3`, `2`, or `1`. Short intervals (1–3s) therefore avoid colliding with `WorkoutStart` / `RestStart` at `t = 0`.
- When `RestSeconds == 0`, finishing a non-final exercise jumps straight to the next `Exercise` and emits `ExerciseStart`.
- When `CurrentExercise == ExerciseCount`, finishing the exercise transitions to `Completed` (never `Rest`) and emits `WorkoutComplete`.
- `ApplyConfig` resets remaining time only when idle or completed; calling it while paused preserves the active workout until reset.

## Audio synthesis and playback

- `SoundSynthesizer.GenerateWav(SoundCue, SoundProfile)` renders 16-bit mono 44.1 kHz PCM WAV across 4 configurable `SoundProfile` themes (`Modern`, `GymBell`, `Retro`, `Soft`) with raised-cosine attack/release envelopes (zero clicks) and per-timbre harmonics/decay.
- Every `(SoundProfile, SoundCue)` combination must produce a distinct waveform, and `SoundProfileCatalog.All` must list every `SoundProfile` (both enforced by tests).
- `SoundPlayerService` allocates and pins every `(SoundProfile, SoundCue)` WAV `byte[]` once at startup via `GCHandle.Alloc(..., GCHandleType.Pinned)` because `winmm.dll` `PlaySound` with `SND_MEMORY | SND_ASYNC` reads the memory asynchronously after returning. Always free handles in `Dispose()` after calling `PlaySound(IntPtr.Zero, IntPtr.Zero, 0)` to halt playback first.

## Persistence (`SettingsStore`)

- Default path: `%AppData%\MyTimer\settings.json`; constructor accepts an explicit `filePath` for isolated tests.
- All loaded configs and presets pass through `TimerConfig.Normalized()` (`ExerciseSeconds` 1–3600, `RestSeconds` 0–3600, `ExerciseCount` 1–99).
- Corrupt or unreadable files fall back to `AppSettings.CreateDefault()`.
- Writes use temp file + `File.Move(..., overwrite: true)` to avoid partial JSON writes on sudden shutdown.

## WPF window mechanics (`MainWindow`)

- Compact borderless card (`Width="288"`, `SizeToContent="Height"`, `WindowStyle="None"`, `AllowsTransparency="True"`).
- `Window_StateChanged` enforces `Topmost = WindowState != WindowState.Minimized`.
- `RestoreWindowPosition` clamps saved `Left`/`Top` inside `SystemParameters.VirtualScreen*` (handling disconnected monitors); `KeepWindowWithinWorkArea` nudges the window upward if expanding the config drawer would cross the bottom of `SystemParameters.WorkArea`.
- `Card_MouseLeftButtonDown` guards `DragMove()` against `InvalidOperationException`.
- `UiTimer_Tick` caps single-tick `Stopwatch` deltas at `2000ms` to survive system sleep/hibernate cleanly.
