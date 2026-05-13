using Microsoft.Win32;

namespace BetterResChanger.Services;

public static class AutostartService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "BetterResChanger";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, false);
        var v = key?.GetValue(ValueName) as string;
        return !string.IsNullOrWhiteSpace(v);
    }

    public static void SetEnabled(bool enabled, string executablePath)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, true)
                          ?? Registry.CurrentUser.CreateSubKey(RunKey, true);
        if (enabled)
        {
            var quoted = executablePath.Contains(' ', StringComparison.Ordinal)
                ? $"\"{executablePath}\""
                : executablePath;
            key.SetValue(ValueName, $"{quoted} --tray");
        }
        else if (key.GetValue(ValueName) is not null)
        {
            key.DeleteValue(ValueName, false);
        }
    }
}
