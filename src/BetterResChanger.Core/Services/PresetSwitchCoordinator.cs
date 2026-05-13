using System.Linq;
using BetterResChanger.Core.Models;

namespace BetterResChanger.Core.Services;

public sealed class PresetSwitchCoordinator
{
    private readonly DisplayConfigService _display;
    private readonly NvapiScalingService _nvapi;
    private readonly Func<AppConfig> _getConfig;

    public PresetSwitchCoordinator(
        DisplayConfigService display,
        NvapiScalingService nvapi,
        Func<AppConfig> getConfig)
    {
        _display = display;
        _nvapi = nvapi;
        _getConfig = getConfig;
    }

    public void ApplyPresetById(string presetId)
    {
        var cfg = _getConfig();
        var preset = cfg.Presets.FirstOrDefault(p => p.Id == presetId);
        ApplyPreset(preset);
    }

    public void ApplyPreset(DisplayPreset? preset)
    {
        if (preset?.Display is null)
            return;

        var cfg = _getConfig();
        var nvMode = preset.NvidiaScalingOverride ?? cfg.GlobalNvidiaScaling;

        if (cfg.PreferNvidiaTopologyApply &&
            _nvapi.TryApplyPresetPreferNvidiaDriver(preset.Display, nvMode))
        {
            // NV path updates modes on existing driver paths; if anything in the snapshot still differs
            // (layout, clone topology, etc.), align with one Windows commit, then restore scaling if needed.
            try
            {
                if (!_display.CaptureActive().SameAs(preset.Display))
                    _display.Apply(preset.Display);
            }
            catch
            {
                // ignore
            }

            _nvapi.ApplyScaling(nvMode);
            return;
        }

        _display.ApplyIfTopologyChanged(preset.Display);
        _nvapi.ApplyScaling(nvMode);
    }
}
