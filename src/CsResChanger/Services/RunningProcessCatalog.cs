using System.Diagnostics;

namespace BetterResChanger.Services;

public sealed record RunningProcessEntry(string DisplayLabel, string ExecutableFileName, bool HasMainWindow);

public static class RunningProcessCatalog
{
    /// <summary>
    /// Applications (first window title per exe), then other processes without a captured window title.
    /// </summary>
    public static (IReadOnlyList<RunningProcessEntry> WithWindows, IReadOnlyList<RunningProcessEntry> Other) GetGrouped()
    {
        var self = Process.GetCurrentProcess().ProcessName;
        var withWindows = new List<RunningProcessEntry>();
        var windowExe = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var p in Process.GetProcesses()
                     .Where(p => !string.IsNullOrEmpty(p.ProcessName))
                     .OrderBy(p => p.MainWindowTitle, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                if (p.ProcessName.Equals(self, StringComparison.OrdinalIgnoreCase))
                    continue;

                var exe = NormalizeExe(p.ProcessName);
                if (p.MainWindowHandle == IntPtr.Zero || string.IsNullOrWhiteSpace(p.MainWindowTitle))
                    continue;

                if (!windowExe.Add(exe))
                    continue;

                withWindows.Add(new RunningProcessEntry($"{p.MainWindowTitle}  —  {exe}", exe, true));
            }
            catch
            {
                // ignore
            }
        }

        withWindows.Sort((a, b) => string.Compare(a.DisplayLabel, b.DisplayLabel, StringComparison.OrdinalIgnoreCase));

        var other = new List<RunningProcessEntry>();
        var otherExe = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var p in Process.GetProcesses()
                     .Where(p => !string.IsNullOrEmpty(p.ProcessName))
                     .OrderBy(p => p.ProcessName, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                if (p.ProcessName.Equals(self, StringComparison.OrdinalIgnoreCase))
                    continue;

                var exe = NormalizeExe(p.ProcessName);
                if (windowExe.Contains(exe))
                    continue;

                if (!otherExe.Add(exe))
                    continue;

                other.Add(new RunningProcessEntry(exe, exe, false));
            }
            catch
            {
                // ignore
            }
        }

        return (withWindows, other);
    }

    private static string NormalizeExe(string processName) =>
        processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? processName : processName + ".exe";
}
