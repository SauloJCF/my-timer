using MyTimer.Core.Models;

namespace MyTimer.Core.Audio;

public static class SoundSynthesizer
{
    public const int SampleRate = 44100;
    private const short BitsPerSample = 16;
    private const short Channels = 1;

    private enum Timbre
    {
        WarmSine,
        Bell,
        WoodClick,
        Chiptune,
        SoftMarimba
    }

    private readonly record struct ToneSegment(
        double[] FrequenciesHz,
        int DurationMs,
        int GapAfterMs = 0,
        double Volume = 0.45,
        int AttackMs = 8,
        int ReleaseMs = 35,
        Timbre Timbre = Timbre.WarmSine,
        double DecayRate = 0.0);

    public static byte[] GenerateWav(SoundCue cue) => GenerateWav(cue, SoundProfile.Modern);

    public static byte[] GenerateWav(SoundCue cue, SoundProfile profile)
    {
        ToneSegment[] segments = profile switch
        {
            SoundProfile.GymBell => BuildGymBellSegments(cue),
            SoundProfile.Retro => BuildRetroSegments(cue),
            SoundProfile.Soft => BuildSoftSegments(cue),
            _ => BuildModernSegments(cue)
        };

        return RenderSegmentsToWav(segments);
    }

    private static ToneSegment[] BuildModernSegments(SoundCue cue) => cue switch
    {
        SoundCue.WorkoutStart =>
        [
            new([659.25], 95, GapAfterMs: 35, Volume: 0.44, AttackMs: 6, ReleaseMs: 28),
            new([880.00, 1318.51], 200, GapAfterMs: 0, Volume: 0.48, AttackMs: 6, ReleaseMs: 85)
        ],
        SoundCue.ExerciseStart =>
        [
            new([1046.50, 523.25], 230, GapAfterMs: 0, Volume: 0.50, AttackMs: 5, ReleaseMs: 95)
        ],
        SoundCue.ExerciseCountdown =>
        [
            new([783.99], 95, GapAfterMs: 0, Volume: 0.40, AttackMs: 5, ReleaseMs: 32)
        ],
        SoundCue.RestStart =>
        [
            new([659.25], 100, GapAfterMs: 30, Volume: 0.42, AttackMs: 8, ReleaseMs: 35),
            new([493.88], 220, GapAfterMs: 0, Volume: 0.44, AttackMs: 8, ReleaseMs: 110)
        ],
        SoundCue.RestCountdown =>
        [
            new([880.00], 90, GapAfterMs: 0, Volume: 0.42, AttackMs: 5, ReleaseMs: 30)
        ],
        SoundCue.WorkoutComplete =>
        [
            new([523.25], 105, GapAfterMs: 25, Volume: 0.44, AttackMs: 6, ReleaseMs: 30),
            new([659.25], 105, GapAfterMs: 25, Volume: 0.46, AttackMs: 6, ReleaseMs: 30),
            new([783.99], 105, GapAfterMs: 25, Volume: 0.48, AttackMs: 6, ReleaseMs: 30),
            new([1046.50, 783.99, 659.25], 440, GapAfterMs: 0, Volume: 0.52, AttackMs: 8, ReleaseMs: 220)
        ],
        _ => [new([783.99], 100)]
    };

    private static ToneSegment[] BuildGymBellSegments(SoundCue cue) => cue switch
    {
        // Single bright boxing ring bell to start round 1
        SoundCue.WorkoutStart =>
        [
            new([830.61], 380, GapAfterMs: 0, Volume: 0.52, AttackMs: 3, ReleaseMs: 90, Timbre: Timbre.Bell, DecayRate: 6.0)
        ],
        // Slightly higher crisp bell for subsequent rounds
        SoundCue.ExerciseStart =>
        [
            new([932.33], 360, GapAfterMs: 0, Volume: 0.52, AttackMs: 3, ReleaseMs: 85, Timbre: Timbre.Bell, DecayRate: 6.5)
        ],
        // Dry percussive woodblock tick before exercise ends
        SoundCue.ExerciseCountdown =>
        [
            new([620.0], 65, GapAfterMs: 0, Volume: 0.45, AttackMs: 2, ReleaseMs: 20, Timbre: Timbre.WoodClick, DecayRate: 26.0)
        ],
        // Double bell strike signaling end of round / rest
        SoundCue.RestStart =>
        [
            new([698.46], 150, GapAfterMs: 25, Volume: 0.48, AttackMs: 3, ReleaseMs: 40, Timbre: Timbre.Bell, DecayRate: 9.0),
            new([622.25], 320, GapAfterMs: 0, Volume: 0.48, AttackMs: 3, ReleaseMs: 80, Timbre: Timbre.Bell, DecayRate: 6.5)
        ],
        // Higher sharp clack counting down to next round
        SoundCue.RestCountdown =>
        [
            new([840.0], 60, GapAfterMs: 0, Volume: 0.46, AttackMs: 2, ReleaseMs: 18, Timbre: Timbre.WoodClick, DecayRate: 28.0)
        ],
        // Classic rapid triple boxing bell for final round end
        SoundCue.WorkoutComplete =>
        [
            new([880.0], 130, GapAfterMs: 25, Volume: 0.50, AttackMs: 3, ReleaseMs: 35, Timbre: Timbre.Bell, DecayRate: 9.0),
            new([880.0], 130, GapAfterMs: 25, Volume: 0.50, AttackMs: 3, ReleaseMs: 35, Timbre: Timbre.Bell, DecayRate: 9.0),
            new([1046.50], 460, GapAfterMs: 0, Volume: 0.54, AttackMs: 3, ReleaseMs: 120, Timbre: Timbre.Bell, DecayRate: 5.0)
        ],
        _ => [new([830.61], 180, Timbre: Timbre.Bell, DecayRate: 7.0)]
    };

    private static ToneSegment[] BuildRetroSegments(SoundCue cue) => cue switch
    {
        // Snappy 3-note arcade power-up on start
        SoundCue.WorkoutStart =>
        [
            new([523.25], 65, GapAfterMs: 18, Volume: 0.34, AttackMs: 3, ReleaseMs: 12, Timbre: Timbre.Chiptune),
            new([659.25], 65, GapAfterMs: 18, Volume: 0.36, AttackMs: 3, ReleaseMs: 12, Timbre: Timbre.Chiptune),
            new([1046.50], 155, GapAfterMs: 0, Volume: 0.38, AttackMs: 3, ReleaseMs: 25, Timbre: Timbre.Chiptune)
        ],
        // Punchy jump-up blip for next exercise
        SoundCue.ExerciseStart =>
        [
            new([783.99], 65, GapAfterMs: 15, Volume: 0.36, AttackMs: 3, ReleaseMs: 12, Timbre: Timbre.Chiptune),
            new([1174.66], 150, GapAfterMs: 0, Volume: 0.38, AttackMs: 3, ReleaseMs: 25, Timbre: Timbre.Chiptune)
        ],
        // Short square-wave blip for exercise countdown
        SoundCue.ExerciseCountdown =>
        [
            new([587.33], 70, GapAfterMs: 0, Volume: 0.32, AttackMs: 3, ReleaseMs: 14, Timbre: Timbre.Chiptune)
        ],
        // Classic 2-note descending pause chime for rest
        SoundCue.RestStart =>
        [
            new([783.99], 75, GapAfterMs: 20, Volume: 0.34, AttackMs: 3, ReleaseMs: 15, Timbre: Timbre.Chiptune),
            new([392.00], 165, GapAfterMs: 0, Volume: 0.34, AttackMs: 3, ReleaseMs: 30, Timbre: Timbre.Chiptune)
        ],
        // Higher anticipatory 8-bit pip for rest countdown
        SoundCue.RestCountdown =>
        [
            new([740.00], 68, GapAfterMs: 0, Volume: 0.33, AttackMs: 3, ReleaseMs: 14, Timbre: Timbre.Chiptune)
        ],
        // 8-bit level-clear fanfare
        SoundCue.WorkoutComplete =>
        [
            new([523.25], 75, GapAfterMs: 15, Volume: 0.35, AttackMs: 3, ReleaseMs: 12, Timbre: Timbre.Chiptune),
            new([659.25], 75, GapAfterMs: 15, Volume: 0.36, AttackMs: 3, ReleaseMs: 12, Timbre: Timbre.Chiptune),
            new([783.99], 75, GapAfterMs: 15, Volume: 0.37, AttackMs: 3, ReleaseMs: 12, Timbre: Timbre.Chiptune),
            new([1046.50], 100, GapAfterMs: 25, Volume: 0.38, AttackMs: 3, ReleaseMs: 18, Timbre: Timbre.Chiptune),
            new([783.99], 75, GapAfterMs: 15, Volume: 0.37, AttackMs: 3, ReleaseMs: 12, Timbre: Timbre.Chiptune),
            new([1046.50, 523.25], 320, GapAfterMs: 0, Volume: 0.40, AttackMs: 3, ReleaseMs: 70, Timbre: Timbre.Chiptune)
        ],
        _ => [new([659.25], 80, Volume: 0.34, Timbre: Timbre.Chiptune)]
    };

    private static ToneSegment[] BuildSoftSegments(SoundCue cue) => cue switch
    {
        // Gentle rising marimba interval
        SoundCue.WorkoutStart =>
        [
            new([392.00], 140, GapAfterMs: 35, Volume: 0.34, AttackMs: 14, ReleaseMs: 55, Timbre: Timbre.SoftMarimba, DecayRate: 4.0),
            new([523.25], 260, GapAfterMs: 0, Volume: 0.36, AttackMs: 14, ReleaseMs: 110, Timbre: Timbre.SoftMarimba, DecayRate: 3.5)
        ],
        // Warm soft bell-like note for next exercise
        SoundCue.ExerciseStart =>
        [
            new([587.33, 293.66], 270, GapAfterMs: 0, Volume: 0.36, AttackMs: 12, ReleaseMs: 115, Timbre: Timbre.SoftMarimba, DecayRate: 3.8)
        ],
        // Low-fatigue soft marimba tap for exercise countdown
        SoundCue.ExerciseCountdown =>
        [
            new([440.00], 110, GapAfterMs: 0, Volume: 0.28, AttackMs: 12, ReleaseMs: 45, Timbre: Timbre.SoftMarimba, DecayRate: 7.5)
        ],
        // Calming descending breath interval for rest
        SoundCue.RestStart =>
        [
            new([440.00], 150, GapAfterMs: 40, Volume: 0.32, AttackMs: 15, ReleaseMs: 65, Timbre: Timbre.SoftMarimba, DecayRate: 4.5),
            new([329.63], 290, GapAfterMs: 0, Volume: 0.34, AttackMs: 15, ReleaseMs: 130, Timbre: Timbre.SoftMarimba, DecayRate: 3.2)
        ],
        // Soft slightly brighter tap before next exercise
        SoundCue.RestCountdown =>
        [
            new([493.88], 105, GapAfterMs: 0, Volume: 0.30, AttackMs: 12, ReleaseMs: 42, Timbre: Timbre.SoftMarimba, DecayRate: 7.5)
        ],
        // Warm zen singing-bowl major triad bloom
        SoundCue.WorkoutComplete =>
        [
            new([392.00], 160, GapAfterMs: 35, Volume: 0.34, AttackMs: 16, ReleaseMs: 70, Timbre: Timbre.SoftMarimba, DecayRate: 3.5),
            new([493.88], 160, GapAfterMs: 35, Volume: 0.35, AttackMs: 16, ReleaseMs: 70, Timbre: Timbre.SoftMarimba, DecayRate: 3.5),
            new([587.33, 392.00, 293.66], 540, GapAfterMs: 0, Volume: 0.38, AttackMs: 20, ReleaseMs: 240, Timbre: Timbre.SoftMarimba, DecayRate: 2.2)
        ],
        _ => [new([440.00], 120, Volume: 0.32, Timbre: Timbre.SoftMarimba)]
    };

    private static byte[] RenderSegmentsToWav(ToneSegment[] segments)
    {
        int totalSamples = 0;
        foreach (var seg in segments)
        {
            totalSamples += MsToSamples(seg.DurationMs) + MsToSamples(seg.GapAfterMs);
        }

        var pcm = new short[totalSamples];
        int offset = 0;

        foreach (var seg in segments)
        {
            int toneSamples = MsToSamples(seg.DurationMs);
            int attackSamples = Math.Min(MsToSamples(seg.AttackMs), toneSamples / 2);
            int releaseSamples = Math.Min(MsToSamples(seg.ReleaseMs), toneSamples / 2);
            int freqCount = Math.Max(1, seg.FrequenciesHz.Length);

            for (int i = 0; i < toneSamples; i++)
            {
                double t = (double)i / SampleRate;

                double wave = 0.0;
                for (int f = 0; f < seg.FrequenciesHz.Length; f++)
                {
                    wave += SampleTimbre(seg.Timbre, seg.FrequenciesHz[f], t);
                }

                wave /= freqCount;

                // Smooth raised-cosine attack and release envelope (eliminates clicks)
                double env = 1.0;
                if (attackSamples > 0 && i < attackSamples)
                {
                    env = 0.5 * (1.0 - Math.Cos(Math.PI * i / attackSamples));
                }
                else if (releaseSamples > 0 && i >= toneSamples - releaseSamples)
                {
                    int releaseIndex = i - (toneSamples - releaseSamples);
                    env = 0.5 * (1.0 + Math.Cos(Math.PI * releaseIndex / releaseSamples));
                }

                if (seg.DecayRate > 0.0)
                {
                    env *= Math.Exp(-seg.DecayRate * t);
                }

                double sample = Math.Clamp(wave * env * seg.Volume, -1.0, 1.0);
                pcm[offset + i] = (short)Math.Round(sample * short.MaxValue);
            }

            offset += toneSamples + MsToSamples(seg.GapAfterMs);
        }

        return EncodePcm16Wav(pcm);
    }

    private static double SampleTimbre(Timbre timbre, double freq, double t)
    {
        double phase = 2.0 * Math.PI * freq * t;
        return timbre switch
        {
            Timbre.WarmSine =>
                0.85 * Math.Sin(phase) +
                0.15 * Math.Sin(2.0 * phase),

            Timbre.Bell =>
                0.50 * Math.Sin(phase) +
                0.24 * Math.Sin(2.0 * phase) * Math.Exp(-3.0 * t) +
                0.16 * Math.Sin(2.76 * phase) * Math.Exp(-6.0 * t) +
                0.10 * Math.Sin(3.98 * phase) * Math.Exp(-9.5 * t),

            Timbre.WoodClick =>
                0.65 * Math.Sin(phase) +
                0.35 * Math.Sin(2.42 * phase) * Math.Exp(-18.0 * t),

            Timbre.Chiptune =>
                0.64 * Math.Sin(phase) +
                0.22 * Math.Sin(3.0 * phase) +
                0.14 * Math.Sin(5.0 * phase),

            Timbre.SoftMarimba =>
                0.92 * Math.Sin(phase) +
                0.08 * Math.Sin(2.0 * phase) * Math.Exp(-6.0 * t),

            _ => Math.Sin(phase)
        };
    }

    private static int MsToSamples(int ms) => (int)Math.Round(SampleRate * (ms / 1000.0));

    private static byte[] EncodePcm16Wav(short[] samples)
    {
        int dataByteCount = samples.Length * (BitsPerSample / 8);
        int byteRate = SampleRate * Channels * (BitsPerSample / 8);
        short blockAlign = (short)(Channels * (BitsPerSample / 8));

        using var ms = new MemoryStream(44 + dataByteCount);
        using var writer = new BinaryWriter(ms);

        // RIFF header
        writer.Write("RIFF"u8);
        writer.Write(36 + dataByteCount);
        writer.Write("WAVE"u8);

        // fmt chunk
        writer.Write("fmt "u8);
        writer.Write(16); // PCM chunk size
        writer.Write((short)1); // PCM format
        writer.Write(Channels);
        writer.Write(SampleRate);
        writer.Write(byteRate);
        writer.Write(blockAlign);
        writer.Write(BitsPerSample);

        // data chunk
        writer.Write("data"u8);
        writer.Write(dataByteCount);

        foreach (short sample in samples)
        {
            writer.Write(sample);
        }

        writer.Flush();
        return ms.ToArray();
    }
}
