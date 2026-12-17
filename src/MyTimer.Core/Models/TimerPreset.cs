namespace MyTimer.Core.Models;

public sealed class TimerPreset
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public int ExerciseSeconds { get; set; } = 30;
    public int RestSeconds { get; set; } = 15;
    public int ExerciseCount { get; set; } = 8;

    public TimerConfig ToConfig() => new TimerConfig
    {
        ExerciseSeconds = ExerciseSeconds,
        RestSeconds = RestSeconds,
        ExerciseCount = ExerciseCount
    }.Normalized();

    public void UpdateFrom(TimerConfig config)
    {
        var normalized = config.Normalized();
        ExerciseSeconds = normalized.ExerciseSeconds;
        RestSeconds = normalized.RestSeconds;
        ExerciseCount = normalized.ExerciseCount;
    }

    public string Summary => $"{ExerciseSeconds}s / {RestSeconds}s • {ExerciseCount}x";
}
