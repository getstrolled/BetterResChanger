using System.Runtime.InteropServices;
using System.Windows.Interop;
using BetterResChanger.Core.Models;

namespace BetterResChanger.Services;

/// <summary>
/// HWND_MESSAGE sink for global hotkeys (RegisterHotKey).
/// </summary>
public sealed class HotkeyHost : IDisposable
{
    public const int HotkeySlot1 = 1;
    public const int HotkeySlot2 = 2;
    public const int HotkeyDefault = 3;

    private const int WmHotkey = 0x0312;
    private HwndSource? _source;
    private readonly HwndSourceHook _hook;

    public HotkeyHost()
    {
        _hook = WndProc;
        var ps = new HwndSourceParameters("BetterResChangerHotkeys")
        {
            Width = 0,
            Height = 0,
            PositionX = 0,
            PositionY = 0,
            ParentWindow = new IntPtr(-3), // HWND_MESSAGE
            WindowStyle = 0
        };
        _source = new HwndSource(ps);
        _source.AddHook(_hook);
    }

    public IntPtr Handle => _source?.Handle ?? IntPtr.Zero;

    public event Action<int>? HotkeyPressed;

    public void SetBindings(HotkeyBinding? slot1, HotkeyBinding? slot2, HotkeyBinding? baseline)
    {
        if (_source is null)
            return;

        var h = _source.Handle;
        Native.UnregisterHotKey(h, HotkeySlot1);
        Native.UnregisterHotKey(h, HotkeySlot2);
        Native.UnregisterHotKey(h, HotkeyDefault);

        TryRegister(h, HotkeySlot1, slot1);
        TryRegister(h, HotkeySlot2, slot2);
        TryRegister(h, HotkeyDefault, baseline);
    }

    private static void TryRegister(IntPtr hwnd, int id, HotkeyBinding? b)
    {
        if (b is null || b.VirtualKey == 0)
            return;
        Native.RegisterHotKey(hwnd, id, b.Modifiers, b.VirtualKey);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey)
        {
            HotkeyPressed?.Invoke(wParam.ToInt32());
            handled = true;
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_source is null)
            return;

        var h = _source.Handle;
        Native.UnregisterHotKey(h, HotkeySlot1);
        Native.UnregisterHotKey(h, HotkeySlot2);
        Native.UnregisterHotKey(h, HotkeyDefault);
        _source.RemoveHook(_hook);
        _source.Dispose();
        _source = null;
    }

    private static class Native
    {
        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    }
}
