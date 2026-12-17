---
name: verify-change
description: >-
  Verify MyTimer code changes before finishing. Use after modifying files under
  src/ or tests/, adding timer phases or sound cues, or changing WPF window or
  settings persistence behavior.
---

Run this checklist before reporting a code change done.

## Steps

1. **Run the verification gate**: execute `.\scripts\verify.ps1`. Every project in `MyTimer.sln` must compile with zero warnings (`TreatWarningsAsErrors=true`) and every test in `MyTimer.Tests` must pass.
2. **Check architectural boundaries**: confirm all new timer logic, config validation, WAV synthesis, and JSON persistence live in `src/MyTimer.Core` with zero WPF/Win32 references, and `src/MyTimer.App` stays a thin UI + audio shell.
3. **Verify test coverage for changed behavior**: confirm any new phase, sound cue, edge case, or persistence field has a deterministic test in `tests/MyTimer.Tests/Program.cs` (and if `SoundCue` changed, confirm the WAV uniqueness test still covers all enum values).
4. **Inspect `git diff --stat` and `git status --short`**: confirm no build artifacts (`bin/`, `obj/`, `dist/`) or stray temporary files are untracked or staged.

## Completion criterion

`.\scripts\verify.ps1` exits `0` on the final edit with all tests passing and `git status` showing only intended changes.
