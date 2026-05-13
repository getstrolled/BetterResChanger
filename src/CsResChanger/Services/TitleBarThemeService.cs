using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using BetterResChanger.Core.Models;

namespace BetterResChanger.Services;

/// <summary>Maps the in-app theme to the non-client (caption) area via DWM when supported.</summary>
public static class TitleBarThemeService
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaBorderColor = 34;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaCaptionTextColor = 36;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref uint attrValue, int attrSize);

    /// <summary>Packs #RRGGBB as a DWM COLORREF (0x00BBGGRR).</summary>
    private static uint ToColorRef(Color c) =>
        (uint)(c.B | ((uint)c.G << 8) | ((uint)c.R << 16));

    public static void Apply(Window window, UiTheme theme)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
            return;

        var dark = theme == UiTheme.Dark;
        var immersive = dark ? 1 : 0;
        _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref immersive, sizeof(int));

        if (Environment.OSVersion.Version.Build < 22000)
            return;

        try
        {
            Color captionBg = dark ? Color.FromRgb(0x17, 0x1A, 0x21) : Color.FromRgb(0xE8, 0xEA, 0xED);
            Color border = dark ? Color.FromRgb(0x16, 0x20, 0x2D) : Color.FromRgb(0xD0, 0xD4, 0xD8);
            Color captionText = dark ? Color.FromRgb(0xDC, 0xDE, 0xDF) : Color.FromRgb(0x1B, 0x28, 0x38);

            if (Application.Current?.Resources.MergedDictionaries is { Count: > 0 } dicts)
            {
                var rd = dicts[0];
                if (rd["AppTitleBar"] is SolidColorBrush b)
                    captionBg = b.Color;
                if (rd["SteamNavBackground"] is SolidColorBrush n)
                    border = n.Color;
                if (rd["AppText"] is SolidColorBrush t)
                    captionText = t.Color;
            }

            uint cap = ToColorRef(captionBg);
            uint edge = ToColorRef(border);
            uint text = ToColorRef(captionText);
            _ = DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref cap, sizeof(uint));
            _ = DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref edge, sizeof(uint));
            _ = DwmSetWindowAttribute(hwnd, DwmwaCaptionTextColor, ref text, sizeof(uint));
        }
        catch
        {
            // optional attributes on older builds
        }
    }
}
