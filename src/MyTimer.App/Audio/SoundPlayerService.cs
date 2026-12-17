using System.Runtime.InteropServices;
using MyTimer.Core.Audio;
using MyTimer.Core.Models;

namespace MyTimer.App.Audio;

public sealed class SoundPlayerService : IDisposable
{
    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndMemory = 0x0004;

    private readonly Dictionary<SoundCue, GCHandle> _pinnedBuffers = new();
    private bool _disposed;

    public bool IsMuted { get; set; }

    public SoundPlayerService()
    {
        foreach (SoundCue cue in Enum.GetValues<SoundCue>())
        {
            byte[] wav = SoundSynthesizer.GenerateWav(cue);
            _pinnedBuffers[cue] = GCHandle.Alloc(wav, GCHandleType.Pinned);
        }
    }

    public void Play(SoundCue cue)
    {
        if (_disposed || IsMuted)
        {
            return;
        }

        if (_pinnedBuffers.TryGetValue(cue, out var handle))
        {
            PlaySound(handle.AddrOfPinnedObject(), IntPtr.Zero, SndMemory | SndAsync | SndNoDefault);
        }
    }

    public void Stop()
    {
        if (_disposed)
        {
            return;
        }

        PlaySound(IntPtr.Zero, IntPtr.Zero, 0);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        PlaySound(IntPtr.Zero, IntPtr.Zero, 0);

        foreach (var handle in _pinnedBuffers.Values)
        {
            if (handle.IsAllocated)
            {
                handle.Free();
            }
        }

        _pinnedBuffers.Clear();
    }

    [DllImport("winmm.dll", SetLastError = false)]
    private static extern bool PlaySound(IntPtr pszSound, IntPtr hmod, uint fdwSound);
}
