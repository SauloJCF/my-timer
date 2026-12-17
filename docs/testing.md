# Testing Reference

`tests/MyTimer.Tests` is a zero-dependency console test runner targeting `net8.0`.

## Running tests

- Full build + tests: `.\scripts\verify.ps1`
- Re-run compiled tests only: `.\scripts\verify.ps1 -SkipBuild` (or `.\tests\MyTimer.Tests\bin\Release\net8.0\MyTimer.Tests.exe`)

## Writing new tests

1. Keep tests deterministic: drive `WorkoutTimerEngine` with explicit `Tick(ms)` calls (e.g., 50ms or 1000ms steps) rather than wall-clock timers or `Thread.Sleep`.
2. Assert exact `SoundCue` sequences and second marks whenever modifying timer transitions or countdown thresholds.
3. Isolate persistence tests in a unique temp directory under `Path.GetTempPath()` and delete it in a `finally` block.
4. Keep every `SoundCue` enum value covered by the WAV validity and uniqueness test.
5. Add every new test via `RunTest("descriptive behavior", () => { ... })` in `tests/MyTimer.Tests/Program.cs`; unhandled exceptions mark the test failed and return exit code `1`.
