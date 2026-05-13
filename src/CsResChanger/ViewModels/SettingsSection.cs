namespace BetterResChanger.ViewModels;

public enum SettingsSection
{
    General,
    Slots,
    Presets,
    Nvidia,
    Rules,
    Hotkeys
}

public sealed record SectionNavItem(SettingsSection Section, string Label);
