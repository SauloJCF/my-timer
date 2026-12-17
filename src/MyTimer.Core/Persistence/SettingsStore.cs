using System.Text.Json;
using System.Text.Json.Serialization;
using MyTimer.Core.Models;

namespace MyTimer.Core.Persistence;

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public string FilePath { get; }

    public SettingsStore(string? filePath = null)
    {
        if (!string.IsNullOrWhiteSpace(filePath))
        {
            FilePath = filePath;
        }
        else
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            FilePath = Path.Combine(appData, "MyTimer", "settings.json");
        }
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                var defaults = AppSettings.CreateDefault();
                Save(defaults);
                return defaults;
            }

            var json = File.ReadAllText(FilePath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions);
            if (settings is null)
            {
                return AppSettings.CreateDefault();
            }

            settings.LastConfig = (settings.LastConfig ?? new TimerConfig()).Normalized();
            settings.Presets ??= [];

            foreach (var preset in settings.Presets)
            {
                if (string.IsNullOrWhiteSpace(preset.Id))
                {
                    preset.Id = Guid.NewGuid().ToString("N");
                }

                if (string.IsNullOrWhiteSpace(preset.Name))
                {
                    preset.Name = "Sem nome";
                }

                preset.UpdateFrom(preset.ToConfig());
            }

            if (settings.ActivePresetId is not null &&
                settings.Presets.All(p => p.Id != settings.ActivePresetId))
            {
                settings.ActivePresetId = null;
            }

            if (!Enum.IsDefined(settings.SoundProfile))
            {
                settings.SoundProfile = SoundProfile.Modern;
            }

            return settings;
        }
        catch
        {
            return AppSettings.CreateDefault();
        }
    }

    public void Save(AppSettings settings)
    {
        var directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        settings.LastConfig = (settings.LastConfig ?? new TimerConfig()).Normalized();

        var json = JsonSerializer.Serialize(settings, SerializerOptions);
        var tempPath = $"{FilePath}.{Guid.NewGuid():N}.tmp";
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, FilePath, overwrite: true);
    }

    public TimerPreset SavePreset(AppSettings settings, string name, TimerConfig config, string? existingId = null)
    {
        var trimmedName = string.IsNullOrWhiteSpace(name) ? "Meu Timer" : name.Trim();
        var normalized = config.Normalized();

        TimerPreset? target = null;
        if (!string.IsNullOrWhiteSpace(existingId))
        {
            target = settings.Presets.FirstOrDefault(p => p.Id == existingId);
        }

        if (target is null)
        {
            target = new TimerPreset
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = trimmedName
            };
            target.UpdateFrom(normalized);
            settings.Presets.Add(target);
        }
        else
        {
            target.Name = trimmedName;
            target.UpdateFrom(normalized);
        }

        settings.ActivePresetId = target.Id;
        settings.LastConfig = normalized;
        Save(settings);
        return target;
    }

    public bool DeletePreset(AppSettings settings, string presetId)
    {
        var removed = settings.Presets.RemoveAll(p => p.Id == presetId) > 0;
        if (removed)
        {
            if (settings.ActivePresetId == presetId)
            {
                settings.ActivePresetId = null;
            }

            Save(settings);
        }

        return removed;
    }
}
