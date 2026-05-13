using System.Runtime.InteropServices;
using BetterResChanger.Core.Models;
using Vanara.PInvoke;

namespace BetterResChanger.Core.Services;

public sealed class DisplayConfigService
{
    public DisplayTopologySnapshot CaptureActive()
    {
        var err = User32.QueryDisplayConfig(
            User32.QDC.QDC_ONLY_ACTIVE_PATHS,
            out Vanara.PInvoke.Gdi32.DISPLAYCONFIG_PATH_INFO[]? paths,
            out Vanara.PInvoke.Gdi32.DISPLAYCONFIG_MODE_INFO[]? modes,
            out _);

        if (err != Win32Error.ERROR_SUCCESS || paths is null || modes is null)
            throw new InvalidOperationException($"QueryDisplayConfig failed: {err}");

        return Pack(paths, modes);
    }

    public void Apply(DisplayTopologySnapshot snapshot)
    {
        if (snapshot.PathCount <= 0 || snapshot.ModeCount <= 0)
            throw new InvalidOperationException("Invalid display snapshot.");

        var paths = UnpackPaths(snapshot);
        var modes = UnpackModes(snapshot);

        // Prefer in-session apply first (lighter than SDC_SAVE_TO_DATABASE). NVIDIA Control Panel
        // often feels snappier partly because it does not always force a persistence write on every tweak.
        var sessionFlags = User32.SDC.SDC_APPLY
                           | User32.SDC.SDC_USE_SUPPLIED_DISPLAY_CONFIG
                           | User32.SDC.SDC_ALLOW_CHANGES;

        var err = User32.SetDisplayConfig(paths, modes, sessionFlags);
        if (err == Win32Error.ERROR_SUCCESS)
            return;

        // Retry with persistence for drivers that require a database commit for this transition.
        err = User32.SetDisplayConfig(
            paths,
            modes,
            sessionFlags | User32.SDC.SDC_SAVE_TO_DATABASE);

        if (err != Win32Error.ERROR_SUCCESS)
            throw new InvalidOperationException($"SetDisplayConfig failed: {err} (0x{(uint)err:X})");
    }

    /// <summary>
    /// Applies only if the live topology differs from <paramref name="snapshot"/>.
    /// Returns true if <see cref="SetDisplayConfig"/> was invoked.
    /// </summary>
    public bool ApplyIfTopologyChanged(DisplayTopologySnapshot snapshot)
    {
        if (snapshot.PathCount <= 0 || snapshot.ModeCount <= 0)
            throw new InvalidOperationException("Invalid display snapshot.");

        try
        {
            if (CaptureActive().SameAs(snapshot))
                return false;
        }
        catch
        {
            // If we cannot read the current config, still attempt apply.
        }

        Apply(snapshot);
        return true;
    }

    public static DisplayTopologySnapshot Pack(
        Vanara.PInvoke.Gdi32.DISPLAYCONFIG_PATH_INFO[] paths,
        Vanara.PInvoke.Gdi32.DISPLAYCONFIG_MODE_INFO[] modes)
    {
        int ps = Marshal.SizeOf<Vanara.PInvoke.Gdi32.DISPLAYCONFIG_PATH_INFO>();
        int ms = Marshal.SizeOf<Vanara.PInvoke.Gdi32.DISPLAYCONFIG_MODE_INFO>();
        var pb = new byte[ps * paths.Length];
        var mb = new byte[ms * modes.Length];
        for (var i = 0; i < paths.Length; i++)
            StructureToByteArray(paths[i], pb.AsSpan(i * ps, ps));
        for (var i = 0; i < modes.Length; i++)
            StructureToByteArray(modes[i], mb.AsSpan(i * ms, ms));

        return new DisplayTopologySnapshot
        {
            PathCount = paths.Length,
            ModeCount = modes.Length,
            PathsBlobBase64 = Convert.ToBase64String(pb),
            ModesBlobBase64 = Convert.ToBase64String(mb)
        };
    }

    public static Vanara.PInvoke.Gdi32.DISPLAYCONFIG_PATH_INFO[] UnpackPaths(DisplayTopologySnapshot s)
    {
        var bytes = Convert.FromBase64String(s.PathsBlobBase64);
        int sz = Marshal.SizeOf<Vanara.PInvoke.Gdi32.DISPLAYCONFIG_PATH_INFO>();
        if (s.PathCount <= 0 || bytes.Length != sz * s.PathCount)
            throw new InvalidOperationException("Corrupt path blob.");
        var arr = new Vanara.PInvoke.Gdi32.DISPLAYCONFIG_PATH_INFO[s.PathCount];
        for (var i = 0; i < arr.Length; i++)
            arr[i] = ByteArrayToStructure<Vanara.PInvoke.Gdi32.DISPLAYCONFIG_PATH_INFO>(bytes.AsSpan(i * sz, sz));
        return arr;
    }

    public static Vanara.PInvoke.Gdi32.DISPLAYCONFIG_MODE_INFO[] UnpackModes(DisplayTopologySnapshot s)
    {
        var bytes = Convert.FromBase64String(s.ModesBlobBase64);
        int sz = Marshal.SizeOf<Vanara.PInvoke.Gdi32.DISPLAYCONFIG_MODE_INFO>();
        if (s.ModeCount <= 0 || bytes.Length != sz * s.ModeCount)
            throw new InvalidOperationException("Corrupt mode blob.");
        var arr = new Vanara.PInvoke.Gdi32.DISPLAYCONFIG_MODE_INFO[s.ModeCount];
        for (var i = 0; i < arr.Length; i++)
            arr[i] = ByteArrayToStructure<Vanara.PInvoke.Gdi32.DISPLAYCONFIG_MODE_INFO>(bytes.AsSpan(i * sz, sz));
        return arr;
    }

    private static void StructureToByteArray<T>(T value, Span<byte> dest) where T : unmanaged
    {
        MemoryMarshal.Write(dest, in value);
    }

    private static T ByteArrayToStructure<T>(ReadOnlySpan<byte> src) where T : unmanaged
    {
        return MemoryMarshal.Read<T>(src);
    }
}
