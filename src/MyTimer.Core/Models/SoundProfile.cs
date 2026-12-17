namespace MyTimer.Core.Models;

public enum SoundProfile
{
    Modern,
    GymBell,
    Retro,
    Soft
}

public sealed record SoundProfileOption(SoundProfile Profile, string DisplayName, string Description);

public static class SoundProfileCatalog
{
    public static IReadOnlyList<SoundProfileOption> All { get; } =
    [
        new(SoundProfile.Modern, "Moderno", "Tons limpos de estúdio"),
        new(SoundProfile.GymBell, "Sino / Boxe", "Gongo metálico e batidas secas"),
        new(SoundProfile.Retro, "Retrô (8-bit)", "Bipes estilo arcade"),
        new(SoundProfile.Soft, "Suave (Zen)", "Notas graves e suaves")
    ];
}
