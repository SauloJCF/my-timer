using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MyTimer.App.Audio;
using MyTimer.Core.Engine;
using MyTimer.Core.Models;
using MyTimer.Core.Persistence;

namespace MyTimer.App;

public partial class MainWindow : Window
{
    private readonly SettingsStore _settingsStore;
    private readonly AppSettings _settings;
    private readonly WorkoutTimerEngine _engine;
    private readonly SoundPlayerService _soundPlayer;
    private readonly DispatcherTimer _uiTimer;
    private readonly DispatcherTimer _feedbackTimer;
    private readonly Stopwatch _tickStopwatch = new();

    private bool _isUpdatingInputs;
    private int _previewCueIndex;

    private static readonly (SoundCue Cue, string Label)[] PreviewCues =
    [
        (SoundCue.WorkoutStart, "Som: Início"),
        (SoundCue.ExerciseCountdown, "Som: Contagem"),
        (SoundCue.RestStart, "Som: Descanso"),
        (SoundCue.WorkoutComplete, "Som: Final")
    ];

    private static readonly SolidColorBrush BlueBrush = new(Color.FromRgb(0x3B, 0x82, 0xF6));
    private static readonly SolidColorBrush GreenBrush = new(Color.FromRgb(0x22, 0xC5, 0x5E));
    private static readonly SolidColorBrush AmberBrush = new(Color.FromRgb(0xF5, 0x9E, 0x0B));
    private static readonly SolidColorBrush OrangeWarnBrush = new(Color.FromRgb(0xFB, 0x92, 0x3C));
    private static readonly SolidColorBrush CyanReadyBrush = new(Color.FromRgb(0x38, 0xBD, 0xF8));
    private static readonly SolidColorBrush PurpleBrush = new(Color.FromRgb(0xA8, 0x55, 0xF7));
    private static readonly SolidColorBrush TextPrimaryBrush = new(Color.FromRgb(0xF8, 0xFA, 0xFC));

    public MainWindow()
    {
        InitializeComponent();

        _settingsStore = new SettingsStore();
        _settings = _settingsStore.Load();

        _soundPlayer = new SoundPlayerService
        {
            IsMuted = _settings.IsMuted,
            Profile = _settings.SoundProfile
        };

        _engine = new WorkoutTimerEngine(_settings.LastConfig);
        _engine.SoundCueTriggered += OnSoundCueTriggered;

        _uiTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(50)
        };
        _uiTimer.Tick += UiTimer_Tick;

        _feedbackTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2.2)
        };
        _feedbackTimer.Tick += (_, _) =>
        {
            _feedbackTimer.Stop();
            SaveFeedbackText.Text = string.Empty;
        };

        RestoreWindowPosition();
        PopulatePresetList();
        PopulateSoundProfiles();
        SyncInputsFromConfig(_engine.Config);
        UpdateMuteVisuals();
        UpdateTimerVisuals();
    }

    private void OnSoundCueTriggered(SoundCue cue)
    {
        _soundPlayer.Play(cue);
    }

    private void UiTimer_Tick(object? sender, EventArgs e)
    {
        if (!_engine.IsRunning)
        {
            _uiTimer.Stop();
            _tickStopwatch.Reset();
            UpdateTimerVisuals();
            return;
        }

        int elapsedMs = (int)_tickStopwatch.ElapsedMilliseconds;
        if (elapsedMs <= 0)
        {
            return;
        }

        _tickStopwatch.Restart();

        // Guard against huge jumps after system sleep/hibernate
        if (elapsedMs > 2000)
        {
            elapsedMs = 2000;
        }

        _engine.Tick(elapsedMs);

        if (!_engine.IsRunning)
        {
            _uiTimer.Stop();
            _tickStopwatch.Reset();
        }

        UpdateTimerVisuals();
    }

    private void RestoreWindowPosition()
    {
        double screenLeft = SystemParameters.VirtualScreenLeft;
        double screenTop = SystemParameters.VirtualScreenTop;
        double screenWidth = SystemParameters.VirtualScreenWidth;
        double screenHeight = SystemParameters.VirtualScreenHeight;

        if (_settings.WindowLeft.HasValue && _settings.WindowTop.HasValue)
        {
            double left = Math.Clamp(_settings.WindowLeft.Value, screenLeft, screenLeft + screenWidth - Width);
            double top = Math.Clamp(_settings.WindowTop.Value, screenTop, screenTop + screenHeight - 120);
            Left = left;
            Top = top;
        }
        else
        {
            // Default to top-right corner of primary work area
            var workArea = SystemParameters.WorkArea;
            Left = Math.Max(workArea.Left + 16, workArea.Right - Width - 16);
            Top = workArea.Top + 16;
        }
    }

    private void PopulatePresetList()
    {
        _isUpdatingInputs = true;
        try
        {
            PresetComboBox.ItemsSource = null;
            PresetComboBox.ItemsSource = _settings.Presets;

            var active = _settings.ActivePresetId is not null
                ? _settings.Presets.FirstOrDefault(p => p.Id == _settings.ActivePresetId)
                : null;

            PresetComboBox.SelectedItem = active;
            PresetNameBox.Text = active?.Name ?? "Meu Timer";
            DeletePresetButton.IsEnabled = active is not null;
        }
        finally
        {
            _isUpdatingInputs = false;
        }
    }

    private void PopulateSoundProfiles()
    {
        _isUpdatingInputs = true;
        try
        {
            SoundProfileComboBox.ItemsSource = SoundProfileCatalog.All;
            SoundProfileComboBox.SelectedItem = SoundProfileCatalog.All
                .FirstOrDefault(o => o.Profile == _settings.SoundProfile)
                ?? SoundProfileCatalog.All[0];
        }
        finally
        {
            _isUpdatingInputs = false;
        }
    }

    private void SyncInputsFromConfig(TimerConfig config)
    {
        _isUpdatingInputs = true;
        try
        {
            ExerciseSecondsBox.Text = config.ExerciseSeconds.ToString();
            RestSecondsBox.Text = config.RestSeconds.ToString();
            ExerciseCountBox.Text = config.ExerciseCount.ToString();
            TotalDurationText.Text = $"Total: {FormatSeconds(config.TotalDurationSeconds)}";
        }
        finally
        {
            _isUpdatingInputs = false;
        }
    }

    private void UpdateMuteVisuals()
    {
        SoundOnIcon.Visibility = _soundPlayer.IsMuted ? Visibility.Collapsed : Visibility.Visible;
        SoundOffIcon.Visibility = _soundPlayer.IsMuted ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateTimerVisuals()
    {
        string timeText = FormatSeconds(_engine.DisplayedSeconds);
        CountdownText.Text = timeText;
        ExerciseCounterText.Text = $"{_engine.CurrentExercise} / {_engine.TotalExercises}";

        var activePreset = _settings.ActivePresetId is not null
            ? _settings.Presets.FirstOrDefault(p => p.Id == _settings.ActivePresetId)
            : null;
        PresetBadgeText.Text = activePreset?.Name ?? "Personalizado";
        ConfigSummaryText.Text = $"{_engine.Config.ExerciseSeconds}s / {_engine.Config.RestSeconds}s • {_engine.Config.ExerciseCount}x";
        TotalDurationText.Text = $"Total: {FormatSeconds(_engine.Config.TotalDurationSeconds)}";

        SolidColorBrush accentBrush;
        string phaseText;
        string titlePrefix;

        switch (_engine.Phase)
        {
            case TimerPhase.Exercise:
                accentBrush = _engine.IsInFinalCountdown ? OrangeWarnBrush : GreenBrush;
                phaseText = _engine.IsRunning ? "EXERCÍCIO" : "PAUSADO";
                titlePrefix = "Exercício";
                break;

            case TimerPhase.Rest:
                accentBrush = _engine.IsInFinalCountdown ? CyanReadyBrush : AmberBrush;
                phaseText = _engine.IsRunning ? "DESCANSO" : "PAUSADO";
                titlePrefix = "Descanso";
                break;

            case TimerPhase.Completed:
                accentBrush = PurpleBrush;
                phaseText = "CONCLUÍDO";
                titlePrefix = "Concluído";
                break;

            default:
                accentBrush = BlueBrush;
                phaseText = "PRONTO";
                titlePrefix = "Pronto";
                break;
        }

        PhaseDot.Fill = accentBrush;
        PhaseLabel.Text = phaseText;
        ProgressFill.Background = accentBrush;
        StartPauseButton.Background = accentBrush;

        CountdownText.Foreground = _engine.IsInFinalCountdown ? accentBrush : TextPrimaryBrush;

        if (!_engine.IsRunning && (_engine.Phase == TimerPhase.Exercise || _engine.Phase == TimerPhase.Rest))
        {
            SubStatusText.Text = _engine.Phase == TimerPhase.Exercise ? "Pausado (exercício)" : "Pausado (descanso)";
            SubStatusText.Visibility = Visibility.Visible;
        }
        else if (_engine.Phase == TimerPhase.Completed)
        {
            SubStatusText.Text = "Treino finalizado!";
            SubStatusText.Foreground = PurpleBrush;
            SubStatusText.Visibility = Visibility.Visible;
        }
        else
        {
            SubStatusText.Visibility = Visibility.Collapsed;
            SubStatusText.Foreground = AmberBrush;
        }

        // Update Play/Pause button
        if (_engine.IsRunning)
        {
            PlayIcon.Visibility = Visibility.Collapsed;
            PauseIcon.Visibility = Visibility.Visible;
            StartPauseLabel.Text = "Pausar";
        }
        else
        {
            PlayIcon.Visibility = Visibility.Visible;
            PauseIcon.Visibility = Visibility.Collapsed;
            StartPauseLabel.Text = _engine.Phase switch
            {
                TimerPhase.Exercise or TimerPhase.Rest => "Continuar",
                TimerPhase.Completed => "Repetir",
                _ => "Iniciar"
            };
        }

        // Update progress bar width
        if (ProgressFill.Parent is FrameworkElement container && container.ActualWidth > 0)
        {
            ProgressFill.Width = container.ActualWidth * _engine.PhaseProgress;
        }
        else
        {
            ProgressFill.Width = 246 * _engine.PhaseProgress;
        }

        // Update window title so taskbar shows live countdown when minimized
        Title = _engine.Phase is TimerPhase.Exercise or TimerPhase.Rest
            ? $"{timeText} • {titlePrefix} ({_engine.CurrentExercise}/{_engine.TotalExercises}) - MyTimer"
            : $"MyTimer - {titlePrefix}";
    }

    private void ApplyConfigFromInputs(bool persist = true)
    {
        if (!int.TryParse(ExerciseSecondsBox.Text, out int exerciseSec))
        {
            exerciseSec = _engine.Config.ExerciseSeconds;
        }

        if (!int.TryParse(RestSecondsBox.Text, out int restSec))
        {
            restSec = _engine.Config.RestSeconds;
        }

        if (!int.TryParse(ExerciseCountBox.Text, out int count))
        {
            count = _engine.Config.ExerciseCount;
        }

        var newConfig = new TimerConfig
        {
            ExerciseSeconds = exerciseSec,
            RestSeconds = restSec,
            ExerciseCount = count
        }.Normalized();

        _engine.ApplyConfig(newConfig);
        _settings.LastConfig = newConfig;

        if (persist)
        {
            _settingsStore.Save(_settings);
        }

        UpdateTimerVisuals();
    }

    private void ShowSaveFeedback(string message)
    {
        SaveFeedbackText.Text = message;
        _feedbackTimer.Stop();
        _feedbackTimer.Start();
    }

    private static string FormatSeconds(int totalSeconds)
    {
        int clamped = Math.Max(0, totalSeconds);
        int minutes = clamped / 60;
        int seconds = clamped % 60;
        return $"{minutes:D2}:{seconds:D2}";
    }

    // --- Event Handlers ---

    private void Card_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
        {
            try
            {
                DragMove();
            }
            catch (InvalidOperationException)
            {
                // Ignore if mouse button was already released before DragMove started.
            }
        }
    }

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        // Always stay on top of other applications unless minimized
        Topmost = WindowState != WindowState.Minimized;
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _uiTimer.Stop();
        _feedbackTimer.Stop();

        if (WindowState == WindowState.Normal)
        {
            _settings.WindowLeft = Left;
            _settings.WindowTop = Top;
        }

        _settings.IsMuted = _soundPlayer.IsMuted;
        _settings.SoundProfile = _soundPlayer.Profile;
        _settings.LastConfig = _engine.Config;
        _settingsStore.Save(_settings);

        _soundPlayer.Dispose();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        // Don't hijack typing inside TextBoxes
        if (Keyboard.FocusedElement is TextBox)
        {
            if (e.Key == Key.Enter)
            {
                ApplyConfigFromInputs();
                SyncInputsFromConfig(_engine.Config);
                Keyboard.ClearFocus();
                e.Handled = true;
            }
            return;
        }

        switch (e.Key)
        {
            case Key.Space:
                StartPauseButton_Click(sender, e);
                e.Handled = true;
                break;
            case Key.R:
                ResetButton_Click(sender, e);
                e.Handled = true;
                break;
            case Key.M:
                MuteButton_Click(sender, e);
                e.Handled = true;
                break;
            case Key.Escape when ConfigPanel.Visibility == Visibility.Visible:
                ConfigPanel.Visibility = Visibility.Collapsed;
                e.Handled = true;
                break;
        }
    }

    private void StartPauseButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_engine.IsRunning)
        {
            // Collapse config panel when starting so the timer stays compact on screen
            if (ConfigPanel.Visibility == Visibility.Visible)
            {
                ApplyConfigFromInputs();
                SyncInputsFromConfig(_engine.Config);
                ConfigPanel.Visibility = Visibility.Collapsed;
            }

            _engine.StartOrResume();
            _tickStopwatch.Restart();
            _uiTimer.Start();
        }
        else
        {
            _engine.Pause();
            _uiTimer.Stop();
            _tickStopwatch.Reset();
        }

        UpdateTimerVisuals();
    }

    private void ResetButton_Click(object sender, RoutedEventArgs e)
    {
        _uiTimer.Stop();
        _tickStopwatch.Reset();
        _soundPlayer.Stop();
        _engine.Reset();
        UpdateTimerVisuals();
    }

    private void MuteButton_Click(object sender, RoutedEventArgs e)
    {
        _soundPlayer.IsMuted = !_soundPlayer.IsMuted;
        if (_soundPlayer.IsMuted)
        {
            _soundPlayer.Stop();
        }

        _settings.IsMuted = _soundPlayer.IsMuted;
        _settingsStore.Save(_settings);
        UpdateMuteVisuals();
    }

    private void ConfigToggleButton_Click(object sender, RoutedEventArgs e)
    {
        bool opening = ConfigPanel.Visibility != Visibility.Visible;
        ConfigPanel.Visibility = opening ? Visibility.Visible : Visibility.Collapsed;
        if (opening)
        {
            SyncInputsFromConfig(_engine.Config);
            UpdateLayout();
            KeepWindowWithinWorkArea();
        }
    }

    private void KeepWindowWithinWorkArea()
    {
        var workArea = SystemParameters.WorkArea;
        if (Top + ActualHeight > workArea.Bottom)
        {
            Top = Math.Max(workArea.Top + 8, workArea.Bottom - ActualHeight - 8);
        }
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void PresetComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingInputs)
        {
            return;
        }

        if (PresetComboBox.SelectedItem is TimerPreset preset)
        {
            _settings.ActivePresetId = preset.Id;
            var config = preset.ToConfig();

            _uiTimer.Stop();
            _tickStopwatch.Reset();
            _engine.Reset();
            _engine.ApplyConfig(config);

            _settings.LastConfig = config;
            _settingsStore.Save(_settings);

            _isUpdatingInputs = true;
            try
            {
                PresetNameBox.Text = preset.Name;
                DeletePresetButton.IsEnabled = true;
            }
            finally
            {
                _isUpdatingInputs = false;
            }

            SyncInputsFromConfig(config);
            UpdateTimerVisuals();
        }
    }

    private void SoundProfileComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingInputs)
        {
            return;
        }

        if (SoundProfileComboBox.SelectedItem is SoundProfileOption option)
        {
            _soundPlayer.Profile = option.Profile;
            _settings.SoundProfile = option.Profile;
            _settingsStore.Save(_settings);
            _previewCueIndex = 0;

            if (!_soundPlayer.IsMuted)
            {
                _soundPlayer.Play(SoundCue.WorkoutStart);
            }

            ShowSaveFeedback($"Som: {option.DisplayName}");
        }
    }

    private void TestSoundButton_Click(object sender, RoutedEventArgs e)
    {
        if (_soundPlayer.IsMuted)
        {
            ShowSaveFeedback("Som silenciado");
            return;
        }

        var (cue, label) = PreviewCues[_previewCueIndex % PreviewCues.Length];
        _previewCueIndex = (_previewCueIndex + 1) % PreviewCues.Length;
        _soundPlayer.Play(cue);
        ShowSaveFeedback(label);
    }

    private void SavePresetButton_Click(object sender, RoutedEventArgs e)
    {
        ApplyConfigFromInputs(persist: false);
        SyncInputsFromConfig(_engine.Config);

        string name = PresetNameBox.Text;
        string? existingId = _settings.ActivePresetId;

        _settingsStore.SavePreset(_settings, name, _engine.Config, existingId);
        PopulatePresetList();
        UpdateTimerVisuals();
        ShowSaveFeedback("Salvo!");
    }

    private void NewPresetButton_Click(object sender, RoutedEventArgs e)
    {
        ApplyConfigFromInputs(persist: false);
        SyncInputsFromConfig(_engine.Config);

        string name = string.IsNullOrWhiteSpace(PresetNameBox.Text)
            ? $"Timer {_settings.Presets.Count + 1}"
            : PresetNameBox.Text.Trim();

        // If name duplicates an existing preset, append a suffix to keep it clear
        if (_settings.Presets.Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            name = $"{name} ({_settings.Presets.Count + 1})";
        }

        _settingsStore.SavePreset(_settings, name, _engine.Config, existingId: null);
        PopulatePresetList();
        UpdateTimerVisuals();
        ShowSaveFeedback("Novo salvo!");
    }

    private void DeletePresetButton_Click(object sender, RoutedEventArgs e)
    {
        if (_settings.ActivePresetId is null)
        {
            return;
        }

        if (_settingsStore.DeletePreset(_settings, _settings.ActivePresetId))
        {
            PopulatePresetList();
            UpdateTimerVisuals();
            ShowSaveFeedback("Excluído");
        }
    }

    private void ExerciseStep_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string raw } && int.TryParse(raw, out int delta))
        {
            int next = Math.Clamp(_engine.Config.ExerciseSeconds + delta,
                TimerConfig.MinExerciseSeconds, TimerConfig.MaxExerciseSeconds);
            UpdateSingleConfigValue(exerciseSec: next);
        }
    }

    private void RestStep_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string raw } && int.TryParse(raw, out int delta))
        {
            int next = Math.Clamp(_engine.Config.RestSeconds + delta,
                TimerConfig.MinRestSeconds, TimerConfig.MaxRestSeconds);
            UpdateSingleConfigValue(restSec: next);
        }
    }

    private void CountStep_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string raw } && int.TryParse(raw, out int delta))
        {
            int next = Math.Clamp(_engine.Config.ExerciseCount + delta,
                TimerConfig.MinExerciseCount, TimerConfig.MaxExerciseCount);
            UpdateSingleConfigValue(count: next);
        }
    }

    private void UpdateSingleConfigValue(int? exerciseSec = null, int? restSec = null, int? count = null)
    {
        var updated = (_engine.Config with
        {
            ExerciseSeconds = exerciseSec ?? _engine.Config.ExerciseSeconds,
            RestSeconds = restSec ?? _engine.Config.RestSeconds,
            ExerciseCount = count ?? _engine.Config.ExerciseCount
        }).Normalized();

        _engine.ApplyConfig(updated);
        _settings.LastConfig = updated;
        _settingsStore.Save(_settings);

        SyncInputsFromConfig(updated);
        UpdateTimerVisuals();
    }

    private void NumericOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !e.Text.All(char.IsDigit);
    }

    private void ConfigInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isUpdatingInputs)
        {
            return;
        }

        ApplyConfigFromInputs(persist: false);
    }

    private void ConfigInput_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_isUpdatingInputs)
        {
            return;
        }

        ApplyConfigFromInputs(persist: true);
        SyncInputsFromConfig(_engine.Config);
    }
}
