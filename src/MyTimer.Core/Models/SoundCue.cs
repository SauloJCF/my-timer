namespace MyTimer.Core.Models;

public enum SoundCue
{
    /// <summary>Played when the workout begins from Idle/Completed.</summary>
    WorkoutStart,

    /// <summary>Played when a new exercise begins after a rest period (or directly when rest is 0).</summary>
    ExerciseStart,

    /// <summary>Countdown beep played at 3, 2, 1 seconds before an exercise ends.</summary>
    ExerciseCountdown,

    /// <summary>Played when an exercise finishes and a rest period begins.</summary>
    RestStart,

    /// <summary>Countdown beep played at 3, 2, 1 seconds before rest ends and the next exercise begins.</summary>
    RestCountdown,

    /// <summary>Distinct celebratory sound played when the final exercise completes.</summary>
    WorkoutComplete
}
