using MyTimer.Core.Models;

namespace MyTimer.Core.Engine;

public sealed class WorkoutTimerEngine
{
    private const int CountdownThresholdSeconds = 3;

    private TimerConfig _config;
    private int _remainingMs;
    private int _phaseDurationMs;
    private int _lastDisplayedSeconds;

    public WorkoutTimerEngine(TimerConfig? initialConfig = null)
    {
        _config = (initialConfig ?? new TimerConfig()).Normalized();
        ResetToIdle();
    }

    public TimerConfig Config => _config;
    public TimerPhase Phase { get; private set; }
    public bool IsRunning { get; private set; }
    public int CurrentExercise { get; private set; }
    public int TotalExercises => _config.ExerciseCount;
    public int RemainingMilliseconds => _remainingMs;
    public int PhaseDurationMilliseconds => _phaseDurationMs;

    public int DisplayedSeconds =>
        Phase == TimerPhase.Completed
            ? 0
            : (int)Math.Ceiling(_remainingMs / 1000.0);

    public double PhaseProgress =>
        _phaseDurationMs <= 0
            ? (Phase == TimerPhase.Completed ? 1.0 : 0.0)
            : Math.Clamp(1.0 - ((double)_remainingMs / _phaseDurationMs), 0.0, 1.0);

    public bool IsInFinalCountdown =>
        IsRunning
        && (Phase == TimerPhase.Exercise || Phase == TimerPhase.Rest)
        && DisplayedSeconds is >= 1 and <= CountdownThresholdSeconds;

    public event Action<SoundCue>? SoundCueTriggered;

    public void ApplyConfig(TimerConfig config)
    {
        _config = config.Normalized();
        if (!IsRunning && (Phase == TimerPhase.Idle || Phase == TimerPhase.Completed))
        {
            ResetToIdle();
        }
    }

    public void StartOrResume()
    {
        if (IsRunning)
        {
            return;
        }

        if (Phase == TimerPhase.Idle || Phase == TimerPhase.Completed)
        {
            BeginExercise(1, SoundCue.WorkoutStart);
            IsRunning = true;
            return;
        }

        IsRunning = true;
    }

    public void Pause()
    {
        if (IsRunning)
        {
            IsRunning = false;
        }
    }

    public void ToggleStartPause()
    {
        if (IsRunning)
        {
            Pause();
        }
        else
        {
            StartOrResume();
        }
    }

    public void Reset()
    {
        ResetToIdle();
    }

    /// <summary>
    /// Advances the timer by <paramref name="elapsedMilliseconds"/> and returns all sound cues triggered.
    /// </summary>
    public IReadOnlyList<SoundCue> Tick(int elapsedMilliseconds)
    {
        var cues = new List<SoundCue>();
        if (!IsRunning || elapsedMilliseconds <= 0)
        {
            return cues;
        }

        if (Phase != TimerPhase.Exercise && Phase != TimerPhase.Rest)
        {
            IsRunning = false;
            return cues;
        }

        int remainingDelta = elapsedMilliseconds;
        while (remainingDelta > 0 && IsRunning)
        {
            // Step to the next whole-second boundary or end of phase so countdown cues are never skipped.
            int msToNextSecondBoundary = _remainingMs % 1000;
            if (msToNextSecondBoundary == 0)
            {
                msToNextSecondBoundary = 1000;
            }

            int step = Math.Min(remainingDelta, Math.Min(_remainingMs, msToNextSecondBoundary));
            _remainingMs -= step;
            remainingDelta -= step;

            if (_remainingMs <= 0)
            {
                var transitionCue = AdvancePhase();
                if (transitionCue.HasValue)
                {
                    cues.Add(transitionCue.Value);
                    SoundCueTriggered?.Invoke(transitionCue.Value);
                }
            }
            else
            {
                int currentDisplayed = DisplayedSeconds;
                if (currentDisplayed < _lastDisplayedSeconds)
                {
                    _lastDisplayedSeconds = currentDisplayed;
                    if (currentDisplayed is >= 1 and <= CountdownThresholdSeconds)
                    {
                        var countdownCue = Phase == TimerPhase.Exercise
                            ? SoundCue.ExerciseCountdown
                            : SoundCue.RestCountdown;
                        cues.Add(countdownCue);
                        SoundCueTriggered?.Invoke(countdownCue);
                    }
                }
            }
        }

        return cues;
    }

    private void ResetToIdle()
    {
        IsRunning = false;
        Phase = TimerPhase.Idle;
        CurrentExercise = 1;
        _phaseDurationMs = _config.ExerciseSeconds * 1000;
        _remainingMs = _phaseDurationMs;
        _lastDisplayedSeconds = DisplayedSeconds;
    }

    private void BeginExercise(int exerciseNumber, SoundCue cue)
    {
        Phase = TimerPhase.Exercise;
        CurrentExercise = exerciseNumber;
        _phaseDurationMs = _config.ExerciseSeconds * 1000;
        _remainingMs = _phaseDurationMs;
        _lastDisplayedSeconds = DisplayedSeconds;
        SoundCueTriggered?.Invoke(cue);
    }

    private SoundCue? AdvancePhase()
    {
        if (Phase == TimerPhase.Exercise)
        {
            if (CurrentExercise >= _config.ExerciseCount)
            {
                Phase = TimerPhase.Completed;
                IsRunning = false;
                _remainingMs = 0;
                _phaseDurationMs = 1;
                _lastDisplayedSeconds = 0;
                return SoundCue.WorkoutComplete;
            }

            if (_config.RestSeconds > 0)
            {
                Phase = TimerPhase.Rest;
                _phaseDurationMs = _config.RestSeconds * 1000;
                _remainingMs = _phaseDurationMs;
                _lastDisplayedSeconds = DisplayedSeconds;
                return SoundCue.RestStart;
            }

            // RestSeconds == 0: go directly to next exercise.
            Phase = TimerPhase.Exercise;
            CurrentExercise++;
            _phaseDurationMs = _config.ExerciseSeconds * 1000;
            _remainingMs = _phaseDurationMs;
            _lastDisplayedSeconds = DisplayedSeconds;
            return SoundCue.ExerciseStart;
        }

        if (Phase == TimerPhase.Rest)
        {
            Phase = TimerPhase.Exercise;
            CurrentExercise++;
            _phaseDurationMs = _config.ExerciseSeconds * 1000;
            _remainingMs = _phaseDurationMs;
            _lastDisplayedSeconds = DisplayedSeconds;
            return SoundCue.ExerciseStart;
        }

        IsRunning = false;
        return null;
    }
}
