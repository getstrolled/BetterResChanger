using System.Collections.ObjectModel;
using System.Windows;
using BetterResChanger;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BetterResChanger.Core.Models;
using BetterResChanger.Core.Services;
using BetterResChanger.Dialogs;
using BetterResChanger.Services;

namespace BetterResChanger.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly AppState _state;
    private readonly DisplayConfigService _display;
    private readonly PresetSwitchCoordinator _coordinator;
    private readonly Action _onHotkeysChanged;
    private readonly Action _onThemeChanged;

    public MainViewModel(
        AppState state,
        DisplayConfigService display,
        PresetSwitchCoordinator coordinator,
        bool nvidiaApiAvailable,
        Action onHotkeysChanged,
        Action onThemeChanged)
    {
        _state = state;
        _display = display;
        _coordinator = coordinator;
        IsNvidiaApiAvailable = nvidiaApiAvailable;
        NvidiaStatusText = nvidiaApiAvailable
            ? "NVAPI initialized: scaling controls are available for NVIDIA-driven displays."
            : "NVAPI unavailable (no NVIDIA driver/GPU or initialization failed). Windows display presets still work.";
        _onHotkeysChanged = onHotkeysChanged;
        _onThemeChanged = onThemeChanged;

        Presets = new ObservableCollection<DisplayPreset>(state.Config.Presets);
        ProcessRules = new ObservableCollection<ProcessRule>(state.Config.ProcessRules);
    }

    public IReadOnlyList<SectionNavItem> ProgramPages { get; } =
        [new(SettingsSection.General, "General & startup")];

    public IReadOnlyList<SectionNavItem> DisplayPages { get; } =
    [
        new(SettingsSection.Slots, "Quick slots & default"),
        new(SettingsSection.Presets, "Presets & monitors")
    ];

    public IReadOnlyList<SectionNavItem> AutomationPages { get; } =
    [
        new(SettingsSection.Rules, "Per-process rules"),
        new(SettingsSection.Hotkeys, "Global hotkeys")
    ];

    public IReadOnlyList<SectionNavItem> DriverPages { get; } =
        [new(SettingsSection.Nvidia, "NVIDIA (NVAPI)")];

    [ObservableProperty] private SettingsSection _currentSection = SettingsSection.General;

    partial void OnCurrentSectionChanged(SettingsSection value)
    {
        OnPropertyChanged(nameof(SelectedProgramPage));
        OnPropertyChanged(nameof(SelectedDisplayPage));
        OnPropertyChanged(nameof(SelectedAutomationPage));
        OnPropertyChanged(nameof(SelectedDriverPage));
    }

    public SectionNavItem? SelectedProgramPage
    {
        get => ProgramPages.FirstOrDefault(p => p.Section == CurrentSection);
        set
        {
            if (value is not null)
                CurrentSection = value.Section;
        }
    }

    public SectionNavItem? SelectedDisplayPage
    {
        get => DisplayPages.FirstOrDefault(p => p.Section == CurrentSection);
        set
        {
            if (value is not null)
                CurrentSection = value.Section;
        }
    }

    public SectionNavItem? SelectedAutomationPage
    {
        get => AutomationPages.FirstOrDefault(p => p.Section == CurrentSection);
        set
        {
            if (value is not null)
                CurrentSection = value.Section;
        }
    }

    public SectionNavItem? SelectedDriverPage
    {
        get => DriverPages.FirstOrDefault(p => p.Section == CurrentSection);
        set
        {
            if (value is not null)
                CurrentSection = value.Section;
        }
    }

    public bool IsNvidiaApiAvailable { get; }

    public string NvidiaStatusText { get; }

    public string AppVersionDisplay => AppMetadata.DisplayVersion;

    public bool StartWithWindows
    {
        get => AutostartService.IsEnabled();
        set
        {
            var path = Environment.ProcessPath;
            if (string.IsNullOrEmpty(path))
                return;
            AutostartService.SetEnabled(value, path);
            OnPropertyChanged();
        }
    }

    public void RefreshFromConfig()
    {
        OnPropertyChanged(nameof(PreferNvidiaTopologyApply));
        OnPropertyChanged(nameof(StartWithWindows));
    }

    public ObservableCollection<DisplayPreset> Presets { get; }

    public ObservableCollection<ProcessRule> ProcessRules { get; }

    public IEnumerable<UiTheme> Themes => Enum.GetValues<UiTheme>();

    public IEnumerable<NvidiaScalingMode> NvidiaModes => Enum.GetValues<NvidiaScalingMode>();

    public UiTheme SelectedTheme
    {
        get => _state.Config.Theme;
        set
        {
            if (_state.Config.Theme == value)
                return;
            _state.Config.Theme = value;
            OnPropertyChanged();
            PersistQuiet();
            _onThemeChanged();
        }
    }

    public NvidiaScalingMode GlobalNvidiaScaling
    {
        get => _state.Config.GlobalNvidiaScaling;
        set
        {
            if (_state.Config.GlobalNvidiaScaling == value)
                return;
            _state.Config.GlobalNvidiaScaling = value;
            OnPropertyChanged();
        }
    }

    public bool PreferNvidiaTopologyApply
    {
        get => _state.Config.PreferNvidiaTopologyApply;
        set
        {
            if (_state.Config.PreferNvidiaTopologyApply == value)
                return;
            _state.Config.PreferNvidiaTopologyApply = value;
            OnPropertyChanged();
            PersistQuiet();
        }
    }

    public string? DefaultPresetId
    {
        get => _state.Config.DefaultPresetId;
        set
        {
            if (_state.Config.DefaultPresetId == value)
                return;
            _state.Config.DefaultPresetId = value ?? "";
            OnPropertyChanged();
        }
    }

    public string? Slot1PresetId
    {
        get => _state.Config.Slot1PresetId;
        set
        {
            if (_state.Config.Slot1PresetId == value)
                return;
            _state.Config.Slot1PresetId = value ?? "";
            OnPropertyChanged();
        }
    }

    public string? Slot2PresetId
    {
        get => _state.Config.Slot2PresetId;
        set
        {
            if (_state.Config.Slot2PresetId == value)
                return;
            _state.Config.Slot2PresetId = value ?? "";
            OnPropertyChanged();
        }
    }

    public string HotkeySlot1Text => FormatHotkey(_state.Config.HotkeySlot1);

    public string HotkeySlot2Text => FormatHotkey(_state.Config.HotkeySlot2);

    public string HotkeyDefaultText => FormatHotkey(_state.Config.HotkeyDefault);

    [RelayCommand]
    private void Save()
    {
        PersistQuiet();
        _onHotkeysChanged();
        MessageBox.Show("Settings saved.", "BetterResChanger", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public void PersistQuiet()
    {
        _state.Config.Presets = Presets.ToList();
        _state.Config.ProcessRules = ProcessRules.ToList();
        _state.Save();
    }

    [RelayCommand]
    private void ImportCurrent(DisplayPreset? preset)
    {
        if (preset is null)
            return;
        preset.Display = _display.CaptureActive();
        MessageBox.Show($"Imported current topology into \"{preset.Name}\".", "BetterResChanger", MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    [RelayCommand]
    private void ApplyPreset(DisplayPreset? preset)
    {
        if (preset is null)
            return;
        try
        {
            _coordinator.ApplyPreset(preset);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Display change failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private void AddPreset()
    {
        var snap = _display.CaptureActive();
        var p = new DisplayPreset
        {
            Name = $"Preset {Presets.Count + 1}",
            Display = snap
        };
        Presets.Add(p);
    }

    [RelayCommand]
    private void RemovePreset(DisplayPreset? preset)
    {
        if (preset is null)
            return;
        if (Presets.Count <= 1)
        {
            MessageBox.Show("At least one preset is required.", "BetterResChanger", MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (preset.Id == _state.Config.DefaultPresetId ||
            preset.Id == _state.Config.Slot1PresetId ||
            preset.Id == _state.Config.Slot2PresetId)
        {
            MessageBox.Show("Change slot/default selections before removing this preset.", "BetterResChanger",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Presets.Remove(preset);
    }

    [RelayCommand]
    private void AddRule()
    {
        ProcessRules.Add(new ProcessRule { ProcessName = "notepad.exe", WhileRunningPresetId = DefaultPresetId ?? "" });
    }

    [RelayCommand]
    private void PickProcess(ProcessRule? rule)
    {
        if (rule is null)
            return;
        var owner = Application.Current.MainWindow;
        var dlg = new ProcessPickerDialog { Owner = owner };
        if (dlg.ShowDialog() == true && !string.IsNullOrWhiteSpace(dlg.SelectedExecutable))
            rule.ProcessName = dlg.SelectedExecutable.Trim();
    }

    [RelayCommand]
    private void RemoveRule(ProcessRule? rule)
    {
        if (rule is not null)
            ProcessRules.Remove(rule);
    }

    [RelayCommand]
    private void ClearHotkey(string? which)
    {
        switch (which)
        {
            case "1":
                _state.Config.HotkeySlot1 = null;
                break;
            case "2":
                _state.Config.HotkeySlot2 = null;
                break;
            case "0":
                _state.Config.HotkeyDefault = null;
                break;
        }

        OnPropertyChanged(nameof(HotkeySlot1Text));
        OnPropertyChanged(nameof(HotkeySlot2Text));
        OnPropertyChanged(nameof(HotkeyDefaultText));
        PersistQuiet();
        _onHotkeysChanged();
    }

    public void CaptureHotkey(string which, Key key, ModifierKeys mods)
    {
        uint fs = 0;
        if (mods.HasFlag(ModifierKeys.Control))
            fs |= 0x0002;
        if (mods.HasFlag(ModifierKeys.Alt))
            fs |= 0x0001;
        if (mods.HasFlag(ModifierKeys.Shift))
            fs |= 0x0004;
        if (mods.HasFlag(ModifierKeys.Windows))
            fs |= 0x0008;

        var vk = (uint)KeyInterop.VirtualKeyFromKey(key);
        if (vk == 0)
            return;

        if (fs == 0)
        {
            MessageBox.Show("Include at least one modifier key (Ctrl, Alt, Shift, or Windows).", "BetterResChanger",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var hb = new HotkeyBinding { Modifiers = fs, VirtualKey = vk };
        switch (which)
        {
            case "1":
                _state.Config.HotkeySlot1 = hb;
                break;
            case "2":
                _state.Config.HotkeySlot2 = hb;
                break;
            case "0":
                _state.Config.HotkeyDefault = hb;
                break;
        }

        OnPropertyChanged(nameof(HotkeySlot1Text));
        OnPropertyChanged(nameof(HotkeySlot2Text));
        OnPropertyChanged(nameof(HotkeyDefaultText));
        PersistQuiet();
        _onHotkeysChanged();
    }

    private static string FormatHotkey(HotkeyBinding? h)
    {
        if (h is null || h.VirtualKey == 0)
            return "(none)";
        var parts = new List<string>();
        if ((h.Modifiers & 0x0002) != 0)
            parts.Add("Ctrl");
        if ((h.Modifiers & 0x0001) != 0)
            parts.Add("Alt");
        if ((h.Modifiers & 0x0004) != 0)
            parts.Add("Shift");
        if ((h.Modifiers & 0x0008) != 0)
            parts.Add("Win");
        try
        {
            var k = KeyInterop.KeyFromVirtualKey((int)h.VirtualKey);
            parts.Add(k.ToString());
        }
        catch
        {
            parts.Add($"VK=0x{h.VirtualKey:X}");
        }

        return string.Join("+", parts);
    }
}
