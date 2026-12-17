using MyTimer.Core.Models;

namespace MyTimer.Core.Audio;

public static class SoundSynthesizer
{
    public const int SampleRate = 44100;
    private const short BitsPerSample = 16;
    private const short Channels = 1;

    private readonly record struct ToneSegment(
        double[] FrequenciesHz,
        int DurationMs,
        int GapAfterMs = 0,
        double Volume = 0.45,
        int AttackMs = 8,
        int ReleaseMs = 35);

    public static byte[] GenerateWav(SoundCue cue)
    {
        ToneSegment[] segments = cue switch
        {
            // Energetic rising double-chime on workout start
            SoundCue.WorkoutStart =>
            [
                new([659.25], 95, GapAfterMs: 35, Volume: 0.44, AttackMs: 6, ReleaseMs: 28),
                new([880.00, 1318.51], 200, GapAfterMs: 0, Volume: 0.48, AttackMs: 6, ReleaseMs: 85)
            ],

            // Bright "GO!" chime when next exercise starts after rest
            SoundCue.ExerciseStart =>
            [
                new([1046.50, 523.25], 230, GapAfterMs: 0, Volume: 0.50, AttackMs: 5, ReleaseMs: 95)
            ],

            // Clean mid-high pip for final 3-2-1 of an exercise
            SoundCue.ExerciseCountdown =>
            [
                new([783.99], 95, GapAfterMs: 0, Volume: 0.40, AttackMs: 5, ReleaseMs: 32)
            ],

            // Relaxing descending double-tone when entering rest
            SoundCue.RestStart =>
            [
                new([659.25], 100, GapAfterMs: 30, Volume: 0.42, AttackMs: 8, ReleaseMs: 35),
                new([493.88], 220, GapAfterMs: 0, Volume: 0.44, AttackMs: 8, ReleaseMs: 110)
            ],

            // Crisp higher anticipatory pip for final 3-2-1 of rest before next exercise
            SoundCue.RestCountdown =>
            [
                new([880.00], 90, GapAfterMs: 0, Volume: 0.42, AttackMs: 5, ReleaseMs: 30)
            ],

            // Celebratory ascending arpeggio + warm major chord for final exercise completion
            SoundCue.WorkoutComplete =>
            [
                new([523.25], 105, GapAfterMs: 25, Volume: 0.44, AttackMs: 6, ReleaseMs: 30),
                new([659.25], 105, GapAfterMs: 25, Volume: 0.46, AttackMs: 6, ReleaseMs: 30),
                new([783.99], 105, GapAfterMs: 25, Volume: 0.48, AttackMs: 6, ReleaseMs: 30),
                new([1046.50, 783.99, 659.25], 440, GapAfterMs: 0, Volume: 0.52, AttackMs: 8, ReleaseMs: 220)
            ],

            _ => [new([783.99], 100)]
        };

        return RenderSegmentsToWav(segments);
    }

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

                // Additive sine + gentle 2nd harmonic for warm, clear tone
                double wave = 0.0;
                for (int f = 0; f < seg.FrequenciesHz.Length; f++)
                {
                    double freq = seg.FrequenciesHz[f];
                    double phase = 2.0 * Math.PI * freq * t;
                    wave += 0.85 * Math.Sin(phase) + 0.15 * Math.Sin(2.0 * phase);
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

                double sample = Math.Clamp(wave * env * seg.Volume, -1.0, 1.0);
                pcm[offset + i] = (short)Math.Round(sample * short.MaxValue);
            }

            offset += toneSamples + MsToSamples(seg.GapAfterMs);
        }

        return EncodePcm16Wav(pcm);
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
