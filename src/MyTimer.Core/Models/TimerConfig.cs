namespace MyTimer.Core.Models;

public sealed record TimerConfig
{
    public const int MinExerciseSeconds = 1;
    public const int MaxExerciseSeconds = 3600;
    public const int MinRestSeconds = 0;
    public const int MaxRestSeconds = 3600;
    public const int MinExerciseCount = 1;
    public const int MaxExerciseCount = 99;

    public int ExerciseSeconds { get; init; } = 30;
    public int RestSeconds { get; init; } = 15;
    public int ExerciseCount { get; init; } = 8;

    public TimerConfig Normalized() => new()
    {
        ExerciseSeconds = Math.Clamp(ExerciseSeconds, MinExerciseSeconds, MaxExerciseSeconds),
        RestSeconds = Math.Clamp(RestSeconds, MinRestSeconds, MaxRestSeconds),
        ExerciseCount = Math.Clamp(ExerciseCount, MinExerciseCount, MaxExerciseCount)
    };

    public int TotalDurationSeconds =>
        (ExerciseSeconds * ExerciseCount) + (RestSeconds * Math.Max(0, ExerciseCount - 1));
}
