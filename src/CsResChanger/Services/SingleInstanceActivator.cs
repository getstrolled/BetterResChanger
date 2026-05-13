using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace BetterResChanger.Services;

public static class SingleInstanceActivator
{
    private const int SwRestore = 9;

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    /// <summary>Brings another process with the same image name to the foreground if it has a main window.</summary>
    public static void TryBringExistingToFront()
    {
        var exe = Path.GetFileNameWithoutExtension(Environment.ProcessPath ?? "BetterResChanger");
        var current = Process.GetCurrentProcess();
        foreach (var p in Process.GetProcessesByName(exe))
        {
            if (p.Id == current.Id)
                continue;
            try
            {
                if (p.MainWindowHandle != IntPtr.Zero)
                {
                    ShowWindow(p.MainWindowHandle, SwRestore);
                    SetForegroundWindow(p.MainWindowHandle);
                    return;
                }
            }
            catch
            {
                // ignore
            }
        }
    }
}
