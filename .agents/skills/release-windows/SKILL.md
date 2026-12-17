---
name: release-windows
description: Build, verify, package a single-file MyTimer.exe, and publish a tagged GitHub Release.
disable-model-invocation: true
---

Create a reproducible Windows release of `MyTimer`.

## Steps

1. **Confirm clean tree**: run `git status --short` on `main`. Commit or stash pending changes before releasing.
2. **Build and package**: run `.\scripts\publish.ps1` (add `-SelfContained` only if the user wants .NET 8 bundled into the exe). Confirm `dist\MyTimer.exe` exists and all tests passed.
3. **Confirm version tag**: ask the user for the semantic version tag (e.g., `v1.0.0`) if not already specified.
4. **Tag and push**: run `git tag <version>` and `git push origin main <version>`.
5. **Publish GitHub Release**: run `gh release create <version> dist\MyTimer.exe --title "MyTimer <version>" --generate-notes` (requires authenticated `gh` CLI outside the sandbox).

## Completion criterion

The git tag exists on `origin`, `dist\MyTimer.exe` is uploaded to the GitHub Release, and the release URL is reported to the user.
