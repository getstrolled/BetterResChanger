using System.ComponentModel;
using System.Linq;
using System.Text.Json.Serialization;

namespace BetterResChanger.Core.Models;

public enum UiTheme
{
    Dark,
    Light
}

public enum NvidiaScalingMode
{
    /// <summary>Do not change NVIDIA scaling via NVAPI.</summary>
    Unchanged = 0,
    Default = 1,
    ToNative = 2,
    ToAspectScanOutToNative = 3,
    GPUScanOutToNative = 4,
    ToAspectScanOutToClosest = 5,
    GPUScanOutToClosest = 6,
    ToClosest = 7,
    Customized = 8
}

public sealed class HotkeyBinding
{
    /// <summary>Combination of MOD_* flags (RegisterHotKey).</summary>
    public uint Modifiers { get; set; }

    /// <summary>Virtual-key code.</summary>
    public uint VirtualKey { get; set; }
}

public sealed class ProcessRule : INotifyPropertyChanged
{
    private string _processName = "";
    private string _whileRunningPresetId = "";

    /// <summary>Executable file name without path, case-insensitive (e.g. notepad.exe).</summary>
    public string ProcessName
    {
        get => _processName;
        set
        {
            if (_processName == value)
                return;
            _processName = value;
            OnPropertyChanged(nameof(ProcessName));
        }
    }

    /// <summary>Preset to apply while any matching process is running.</summary>
    public string WhileRunningPresetId
    {
        get => _whileRunningPresetId;
        set
        {
            if (_whileRunningPresetId == value)
                return;
            _whileRunningPresetId = value;
            OnPropertyChanged(nameof(WhileRunningPresetId));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed class DisplayPreset : INotifyPropertyChanged
{
    private string _name = "Preset";
    private DisplayTopologySnapshot? _display;
    private NvidiaScalingMode? _nvidiaScalingOverride;

    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name
    {
        get => _name;
        set
        {
            if (_name == value)
                return;
            _name = value;
            OnPropertyChanged(nameof(Name));
        }
    }

    public DisplayTopologySnapshot? Display
    {
        get => _display;
        set
        {
            if (ReferenceEquals(_display, value))
                return;
            _display = value;
            OnPropertyChanged(nameof(Display));
            OnPropertyChanged(nameof(TopologySummary));
        }
    }

    public NvidiaScalingMode? NvidiaScalingOverride
    {
        get => _nvidiaScalingOverride;
        set
        {
            if (_nvidiaScalingOverride == value)
                return;
            _nvidiaScalingOverride = value;
            OnPropertyChanged(nameof(NvidiaScalingOverride));
        }
    }

    [JsonIgnore]
    public string TopologySummary =>
        Display is null ? "No snapshot" : $"{Display.PathCount} paths / {Display.ModeCount} modes";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed class AppConfig
{
    public int Version { get; set; } = 1;

    public UiTheme Theme { get; set; } = UiTheme.Dark;

    /// <summary>Restored after monitored processes exit.</summary>
    public string DefaultPresetId { get; set; } = "";

    /// <summary>Applied after Windows display change when NVAPI is available.</summary>
    public NvidiaScalingMode GlobalNvidiaScaling { get; set; } = NvidiaScalingMode.Unchanged;

    /// <summary>
    /// When true and NVAPI succeeds, apply resolution/refresh/scaling with a single NVAPI <c>SetDisplayConfig</c>
    /// (skips Windows <c>SetDisplayConfig</c> for potentially smoother transitions on all-NVIDIA setups).
    /// Falls back to Windows CCD if matching fails (hybrid GPU, non-NVIDIA path, or driver rejects NVAPI apply).
    /// </summary>
    public bool PreferNvidiaTopologyApply { get; set; }

    /// <summary>Set after the one-time NVIDIA recommendation dialog is dismissed.</summary>
    public bool NvidiaOptimizationTipShown { get; set; }

    public List<DisplayPreset> Presets { get; set; } = new();

    public List<ProcessRule> ProcessRules { get; set; } = new();

    public HotkeyBinding? HotkeySlot1 { get; set; }
    public HotkeyBinding? HotkeySlot2 { get; set; }
    public HotkeyBinding? HotkeyDefault { get; set; }

    /// <summary>Slot preset ids for tray / hotkeys (two quick presets).</summary>
    public string Slot1PresetId { get; set; } = "";

    public string Slot2PresetId { get; set; } = "";

    [JsonIgnore]
    public DisplayPreset? DefaultPreset =>
        Presets.FirstOrDefault(p => p.Id == DefaultPresetId);

    [JsonIgnore]
    public DisplayPreset? Slot1Preset =>
        Presets.FirstOrDefault(p => p.Id == Slot1PresetId);

    [JsonIgnore]
    public DisplayPreset? Slot2Preset =>
        Presets.FirstOrDefault(p => p.Id == Slot2PresetId);
}
