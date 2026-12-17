namespace MyTimer.Core.Models;

public sealed class AppSettings
{
    public TimerConfig LastConfig { get; set; } = new();
    public string? ActivePresetId { get; set; }
    public List<TimerPreset> Presets { get; set; } = [];
    public bool IsMuted { get; set; }
    public SoundProfile SoundProfile { get; set; } = SoundProfile.Modern;
    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set; }

    public static AppSettings CreateDefault()
    {
        var tabata = new TimerPreset
        {
            Id = "preset-tabata",
            Name = "Tabata",
            ExerciseSeconds = 20,
            RestSeconds = 10,
            ExerciseCount = 8
        };

        var hiit = new TimerPreset
        {
            Id = "preset-hiit",
            Name = "HIIT 40/20",
            ExerciseSeconds = 40,
            RestSeconds = 20,
            ExerciseCount = 6
        };

        var quick = new TimerPreset
        {
            Id = "preset-quick",
            Name = "Treino Rápido",
            ExerciseSeconds = 30,
            RestSeconds = 15,
            ExerciseCount = 5
        };

        return new AppSettings
        {
            LastConfig = quick.ToConfig(),
            ActivePresetId = quick.Id,
            Presets = [quick, tabata, hiit],
            IsMuted = false
        };
    }
}
