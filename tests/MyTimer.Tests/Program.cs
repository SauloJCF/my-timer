using System.Text;
using MyTimer.Core.Audio;
using MyTimer.Core.Engine;
using MyTimer.Core.Models;
using MyTimer.Core.Persistence;

int passed = 0;
int failed = 0;

void RunTest(string name, Action test)
{
    try
    {
        test();
        Console.WriteLine($"[PASS] {name}");
        passed++;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[FAIL] {name}: {ex.Message}");
        failed++;
    }
}

void AssertEqual<T>(T expected, T actual, string? message = null)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        throw new Exception($"{message ?? "Assertion failed"}: expected '{expected}', got '{actual}'.");
    }
}

void AssertTrue(bool condition, string message)
{
    if (!condition)
    {
        throw new Exception(message);
    }
}

void AssertSequenceEqual<T>(IReadOnlyList<T> expected, IReadOnlyList<T> actual, string? message = null)
{
    if (expected.Count != actual.Count || !expected.SequenceEqual(actual))
    {
        throw new Exception(
            $"{message ?? "Sequence mismatch"}: expected [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}].");
    }
}

// 1. Full workout lifecycle + exact sound cues
RunTest("Full workout triggers start, exercise countdown (3-2-1), rest start, rest countdown (3-2-1), next exercise start, and final completion cues", () =>
{
    var config = new TimerConfig
    {
        ExerciseSeconds = 5,
        RestSeconds = 4,
        ExerciseCount = 2
    };

    var engine = new WorkoutTimerEngine(config);
    var recorded = new List<(int SecondMark, SoundCue Cue, TimerPhase Phase, int Exercise)>();
    int elapsedSeconds = 0;

    engine.SoundCueTriggered += cue =>
        recorded.Add((elapsedSeconds, cue, engine.Phase, engine.CurrentExercise));

    AssertEqual(TimerPhase.Idle, engine.Phase);
    AssertEqual(5, engine.DisplayedSeconds);

    engine.StartOrResume();
    AssertEqual(TimerPhase.Exercise, engine.Phase);
    AssertEqual(1, engine.CurrentExercise);
    AssertTrue(engine.IsRunning, "Engine should be running after start.");

    // Simulate 50ms UI ticks for 14 seconds total (5s ex1 + 4s rest + 5s ex2)
    for (int step = 1; step <= 280; step++)
    {
        if (step % 20 == 0)
        {
            elapsedSeconds = step / 20;
        }
        engine.Tick(50);
    }

    AssertEqual(TimerPhase.Completed, engine.Phase);
    AssertEqual(false, engine.IsRunning);
    AssertEqual(0, engine.DisplayedSeconds);

    var expectedCues = new List<SoundCue>
    {
        SoundCue.WorkoutStart,      // t=0s: Start Exercise 1 (5s)
        SoundCue.ExerciseCountdown, // t=2s: 3s left in Ex 1
        SoundCue.ExerciseCountdown, // t=3s: 2s left in Ex 1
        SoundCue.ExerciseCountdown, // t=4s: 1s left in Ex 1
        SoundCue.RestStart,         // t=5s: Rest begins (4s)
        SoundCue.RestCountdown,     // t=6s: 3s left in Rest
        SoundCue.RestCountdown,     // t=7s: 2s left in Rest
        SoundCue.RestCountdown,     // t=8s: 1s left in Rest
        SoundCue.ExerciseStart,     // t=9s: Exercise 2 begins (5s)
        SoundCue.ExerciseCountdown, // t=11s: 3s left in Ex 2
        SoundCue.ExerciseCountdown, // t=12s: 2s left in Ex 2
        SoundCue.ExerciseCountdown, // t=13s: 1s left in Ex 2
        SoundCue.WorkoutComplete    // t=14s: Final exercise finished!
    };

    AssertSequenceEqual(expectedCues, recorded.Select(r => r.Cue).ToList(), "Sound cue sequence");
    AssertEqual(0, recorded[0].SecondMark, "WorkoutStart time");
    AssertEqual(2, recorded[1].SecondMark, "Ex1 countdown 3s time");
    AssertEqual(5, recorded[4].SecondMark, "RestStart time");
    AssertEqual(6, recorded[5].SecondMark, "Rest countdown 3s time");
    AssertEqual(9, recorded[8].SecondMark, "Ex2 start time");
    AssertEqual(14, recorded[12].SecondMark, "WorkoutComplete time");
});

// 2. Zero rest skips rest phase directly into next exercise
RunTest("Zero rest skips rest phase and goes directly to next exercise", () =>
{
    var engine = new WorkoutTimerEngine(new TimerConfig
    {
        ExerciseSeconds = 4,
        RestSeconds = 0,
        ExerciseCount = 2
    });

    var cues = new List<SoundCue>();
    engine.SoundCueTriggered += c => cues.Add(c);

    engine.StartOrResume();
    for (int i = 0; i < 8; i++)
    {
        engine.Tick(1000);
    }

    AssertEqual(TimerPhase.Completed, engine.Phase);
    AssertSequenceEqual(
        [
            SoundCue.WorkoutStart,
            SoundCue.ExerciseCountdown, SoundCue.ExerciseCountdown, SoundCue.ExerciseCountdown,
            SoundCue.ExerciseStart,
            SoundCue.ExerciseCountdown, SoundCue.ExerciseCountdown, SoundCue.ExerciseCountdown,
            SoundCue.WorkoutComplete
        ],
        cues);
});

// 3. Single exercise has no rest phase and ends with WorkoutComplete
RunTest("Single exercise finishes immediately with WorkoutComplete", () =>
{
    var engine = new WorkoutTimerEngine(new TimerConfig
    {
        ExerciseSeconds = 3,
        RestSeconds = 10,
        ExerciseCount = 1
    });

    var cues = new List<SoundCue>();
    engine.SoundCueTriggered += c => cues.Add(c);

    engine.StartOrResume();
    engine.Tick(3000);

    AssertEqual(TimerPhase.Completed, engine.Phase);
    AssertSequenceEqual(
        [
            SoundCue.WorkoutStart,
            SoundCue.ExerciseCountdown, // at 2s remaining
            SoundCue.ExerciseCountdown, // at 1s remaining
            SoundCue.WorkoutComplete    // at 0s
        ],
        cues);
});

// 4. Pause and resume preserves exact remaining milliseconds
RunTest("Pause and resume preserves remaining time without re-triggering WorkoutStart", () =>
{
    var engine = new WorkoutTimerEngine(new TimerConfig
    {
        ExerciseSeconds = 10,
        RestSeconds = 5,
        ExerciseCount = 2
    });

    var cues = new List<SoundCue>();
    engine.SoundCueTriggered += c => cues.Add(c);

    engine.StartOrResume();
    engine.Tick(1450); // 8550ms left
    engine.Pause();
    engine.Tick(5000); // Should be ignored while paused

    AssertEqual(8550, engine.RemainingMilliseconds);
    AssertEqual(9, engine.DisplayedSeconds);

    engine.StartOrResume();
    AssertSequenceEqual([SoundCue.WorkoutStart], cues, "Resume must not replay WorkoutStart");

    engine.Tick(550); // 8000ms left
    AssertEqual(8, engine.DisplayedSeconds);
});

// 5. WAV synthesizer produces valid distinct PCM 16-bit WAV headers and audio for every profile & cue
RunTest("SoundSynthesizer generates valid distinct WAV payloads for all SoundProfiles and SoundCues", () =>
{
    var allProfiles = Enum.GetValues<SoundProfile>();
    var allCues = Enum.GetValues<SoundCue>();
    var catalogProfiles = SoundProfileCatalog.All.Select(o => o.Profile).ToArray();

    AssertEqual(allProfiles.Length, catalogProfiles.Length, "SoundProfileCatalog should expose every SoundProfile");
    foreach (var profile in allProfiles)
    {
        AssertTrue(catalogProfiles.Contains(profile), $"SoundProfileCatalog missing {profile}");
    }

    var allHashes = new HashSet<string>();
    foreach (SoundProfile profile in allProfiles)
    {
        var profileHashes = new HashSet<string>();
        foreach (SoundCue cue in allCues)
        {
            byte[] wav = SoundSynthesizer.GenerateWav(cue, profile);
            AssertTrue(wav.Length > 44, $"WAV for ({profile}, {cue}) must contain PCM samples.");
            AssertEqual("RIFF", Encoding.ASCII.GetString(wav, 0, 4), $"RIFF header for ({profile}, {cue})");
            AssertEqual("WAVE", Encoding.ASCII.GetString(wav, 8, 4), $"WAVE header for ({profile}, {cue})");
            AssertEqual("fmt ", Encoding.ASCII.GetString(wav, 12, 4), $"fmt header for ({profile}, {cue})");
            AssertEqual("data", Encoding.ASCII.GetString(wav, 36, 4), $"data header for ({profile}, {cue})");

            string hash = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(wav));
            AssertTrue(profileHashes.Add(hash), $"Duplicate waveform inside profile {profile} for cue {cue}");
            AssertTrue(allHashes.Add(hash), $"Duplicate waveform across profiles for ({profile}, {cue})");
        }
    }

    AssertEqual(allProfiles.Length * allCues.Length, allHashes.Count, "Every (SoundProfile, SoundCue) waveform should be unique");
});

// 6. Settings persistence (load defaults, save preset, update preset, reload, delete, sound profile & legacy compat)
RunTest("SettingsStore persists last config, named presets, and SoundProfile with backward compatibility", () =>
{
    string tempDir = Path.Combine(Path.GetTempPath(), $"MyTimerTest_{Guid.NewGuid():N}");
    string tempFile = Path.Combine(tempDir, "settings.json");

    try
    {
        var store = new SettingsStore(tempFile);
        var settings = store.Load();
        AssertTrue(File.Exists(tempFile), "Default settings file should be created on first load.");
        AssertTrue(settings.Presets.Count >= 3, "Default presets should be seeded.");
        AssertEqual(SoundProfile.Modern, settings.SoundProfile, "Default SoundProfile");

        settings.SoundProfile = SoundProfile.GymBell;
        var custom = store.SavePreset(settings, "Meu HIIT", new TimerConfig
        {
            ExerciseSeconds = 45,
            RestSeconds = 15,
            ExerciseCount = 10
        });

        // Reload from disk with a new store instance
        var reloaded = new SettingsStore(tempFile).Load();
        AssertEqual(custom.Id, reloaded.ActivePresetId);
        AssertEqual(SoundProfile.GymBell, reloaded.SoundProfile, "Persisted SoundProfile");
        AssertEqual(45, reloaded.LastConfig.ExerciseSeconds);
        AssertEqual(15, reloaded.LastConfig.RestSeconds);
        AssertEqual(10, reloaded.LastConfig.ExerciseCount);

        var loadedPreset = reloaded.Presets.FirstOrDefault(p => p.Id == custom.Id);
        AssertTrue(loadedPreset is not null, "Saved preset must exist after reload.");
        AssertEqual("Meu HIIT", loadedPreset!.Name);

        // Update existing preset
        store.SavePreset(reloaded, "Meu HIIT Pro", new TimerConfig
        {
            ExerciseSeconds = 50,
            RestSeconds = 10,
            ExerciseCount = 12
        }, existingId: custom.Id);

        var reloadedAgain = new SettingsStore(tempFile).Load();
        var updatedPreset = reloadedAgain.Presets.Single(p => p.Id == custom.Id);
        AssertEqual("Meu HIIT Pro", updatedPreset.Name);
        AssertEqual(50, updatedPreset.ExerciseSeconds);

        // Delete preset
        bool deleted = store.DeletePreset(reloadedAgain, custom.Id);
        AssertTrue(deleted, "Preset deletion should succeed.");
        var afterDelete = new SettingsStore(tempFile).Load();
        AssertTrue(afterDelete.Presets.All(p => p.Id != custom.Id), "Deleted preset must be removed.");

        // Backward compatibility: legacy JSON without SoundProfile defaults to SoundProfile.Modern
        File.WriteAllText(tempFile, """
        {
          "LastConfig": { "ExerciseSeconds": 25, "RestSeconds": 10, "ExerciseCount": 4 },
          "Presets": [],
          "IsMuted": false
        }
        """);
        var legacy = new SettingsStore(tempFile).Load();
        AssertEqual(25, legacy.LastConfig.ExerciseSeconds);
        AssertEqual(SoundProfile.Modern, legacy.SoundProfile, "Legacy settings should default SoundProfile to Modern");
    }
    finally
    {
        if (Directory.Exists(tempDir))
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
});

Console.WriteLine($"\nSummary: {passed} passed, {failed} failed.");
return failed == 0 ? 0 : 1;
