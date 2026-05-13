using System.Text.Json;
using System.Text.Json.Serialization;
using BetterResChanger.Core.Models;
using BetterResChanger.Core.Services;

namespace BetterResChanger.Core;

public sealed class ConfigRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public AppConfig LoadOrCreate(DisplayConfigService display)
    {
        Directory.CreateDirectory(ConfigPaths.AppFolder);
        if (!File.Exists(ConfigPaths.ConfigFile) && File.Exists(ConfigPaths.LegacyConfigFile))
        {
            try
            {
                File.Copy(ConfigPaths.LegacyConfigFile, ConfigPaths.ConfigFile, overwrite: false);
            }
            catch
            {
                // keep going; may create fresh below
            }
        }

        if (!File.Exists(ConfigPaths.ConfigFile))
        {
            var cfg = CreateInitial(display);
            Save(cfg);
            return cfg;
        }

        var json = File.ReadAllText(ConfigPaths.ConfigFile);
        var loaded = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);
        if (loaded is null || loaded.Presets.Count == 0)
        {
            var cfg = CreateInitial(display);
            Save(cfg);
            return cfg;
        }

        return loaded;
    }

    public void Save(AppConfig config)
    {
        Directory.CreateDirectory(ConfigPaths.AppFolder);
        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(ConfigPaths.ConfigFile, json);
    }

    private static AppConfig CreateInitial(DisplayConfigService display)
    {
        var snap = display.CaptureActive();
        var baselineId = Guid.NewGuid().ToString("N");
        var aId = Guid.NewGuid().ToString("N");
        var bId = Guid.NewGuid().ToString("N");

        var baseline = new DisplayPreset
        {
            Id = baselineId,
            Name = "Baseline (default)",
            Display = snap
        };
        var presetA = new DisplayPreset { Id = aId, Name = "Preset A", Display = snap };
        var presetB = new DisplayPreset { Id = bId, Name = "Preset B", Display = snap };

        return new AppConfig
        {
            DefaultPresetId = baselineId,
            Slot1PresetId = aId,
            Slot2PresetId = bId,
            Presets = new List<DisplayPreset> { baseline, presetA, presetB },
            HotkeySlot1 = new HotkeyBinding { Modifiers = 0x0002 | 0x0001, VirtualKey = 0x31 }, // Ctrl+Alt+1
            HotkeySlot2 = new HotkeyBinding { Modifiers = 0x0002 | 0x0001, VirtualKey = 0x32 },
            HotkeyDefault = new HotkeyBinding { Modifiers = 0x0002 | 0x0001, VirtualKey = 0x30 }
        };
    }
}
