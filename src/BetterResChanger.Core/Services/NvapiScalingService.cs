using BetterResChanger.Core.Models;
using NvAPIWrapper;
using NvAPIWrapper.Display;
using NvAPIWrapper.Native.Display;
using NvAPIWrapper.Native.Display.Structures;
using NvAPIWrapper.Native.Interfaces.Display;

namespace BetterResChanger.Core.Services;

/// <summary>
/// Optional NVIDIA display changes via NVAPI (NvAPIWrapper.Net loads nvapi64.dll from the driver install).
/// </summary>
public sealed class NvapiScalingService : IDisposable
{
    private readonly object _lock = new();
    private bool _initialized;
    private bool _unavailable;

    public bool IsDriverPresent
    {
        get
        {
            lock (_lock)
            {
                EnsureInit();
                return _initialized;
            }
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            if (!_initialized)
                return;
            try
            {
                NVIDIA.Unload();
            }
            catch
            {
                // ignore
            }

            _initialized = false;
        }
    }

    /// <summary>
    /// Attempts one NVAPI <see cref="NvAPIWrapper.Native.DisplayApi.SetDisplayConfig"/> using the current driver path list,
    /// updated from a Windows CCD snapshot (target modes) plus optional scaling. Returns false if NVAPI is unavailable,
    /// matching fails, or the driver rejects the commit (caller should use Windows <c>SetDisplayConfig</c>).
    /// </summary>
    public bool TryApplyPresetPreferNvidiaDriver(DisplayTopologySnapshot? snapshot, NvidiaScalingMode scalingMode)
    {
        if (snapshot is null || snapshot.ModeCount <= 0 || snapshot.PathCount <= 0)
            return false;

        Dictionary<uint, (int Width, int Height, uint RefreshMillihertz)> desiredByTargetId;
        try
        {
            desiredByTargetId = ExtractDesiredTargetModes(snapshot);
        }
        catch
        {
            return false;
        }

        if (desiredByTargetId.Count == 0)
            return false;

        var scalingNative = Map(scalingMode);

        NvAPIWrapper.Native.Interfaces.Display.IPathInfo[]? paths = null;
        lock (_lock)
        {
            EnsureInit();
            if (!_initialized)
                return false;

            paths = NvAPIWrapper.Native.DisplayApi.GetDisplayConfig();
        }

        if (paths is null || paths.Length == 0)
            return false;

        try
        {
            var matchedTargets = 0;
            var anyMutation = false;

            foreach (var ip in paths)
            {
                if (ip is not PathInfo path)
                    continue;

                foreach (var t in path.TargetsInfo)
                {
                    if (t is not PathTargetInfo pti)
                        continue;

                    if (!TryGetDesired(desiredByTargetId, pti, out var want))
                        continue;

                    matchedTargets++;

                    var cur = path.Resolution;
                    if (cur.Width != want.Width || cur.Height != want.Height)
                    {
                        path.Resolution = new Resolution(want.Width, want.Height, cur.ColorDepth);
                        anyMutation = true;
                    }

                    if (want.RefreshMillihertz != 0 && pti.RefreshRateInMillihertz != want.RefreshMillihertz)
                    {
                        pti.RefreshRateInMillihertz = want.RefreshMillihertz;
                        anyMutation = true;
                    }

                    if (scalingNative is { } sc && pti.Scaling != sc)
                    {
                        pti.Scaling = sc;
                        anyMutation = true;
                    }
                }
            }

            // All targets described in the snapshot must map to an NVAPI path, otherwise topology is hybrid / unknown.
            if (matchedTargets != desiredByTargetId.Count)
                return false;

            if (!anyMutation)
                return true;

            lock (_lock)
            {
                if (_initialized)
                    NvAPIWrapper.Native.DisplayApi.SetDisplayConfig(paths, DisplayConfigFlags.None);
            }

            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            foreach (var p in paths)
            {
                if (p is IDisposable d)
                    d.Dispose();
            }
        }
    }

    private static bool TryGetDesired(
        Dictionary<uint, (int Width, int Height, uint RefreshMillihertz)> desiredByTargetId,
        PathTargetInfo pti,
        out (int Width, int Height, uint RefreshMillihertz) want)
    {
        var iface = (IPathTargetInfo)pti;
        if (desiredByTargetId.TryGetValue(iface.DisplayId, out want))
            return true;

        if (pti.WindowsCCDTargetId != 0 && desiredByTargetId.TryGetValue(pti.WindowsCCDTargetId, out want))
            return true;

        want = default;
        return false;
    }

    private static Dictionary<uint, (int Width, int Height, uint RefreshMillihertz)> ExtractDesiredTargetModes(
        DisplayTopologySnapshot snapshot)
    {
        var map = new Dictionary<uint, (int, int, uint)>();
        foreach (var mode in DisplayConfigService.UnpackModes(snapshot))
        {
            if (mode.infoType != Vanara.PInvoke.Gdi32.DISPLAYCONFIG_MODE_INFO_TYPE.DISPLAYCONFIG_MODE_INFO_TYPE_TARGET)
                continue;

            var vs = mode.targetMode.targetVideoSignalInfo;
            var w = (int)vs.activeSize.cx;
            var h = (int)vs.activeSize.cy;
            uint mHz = 0;
            var num = vs.vSyncFreq.Numerator;
            var den = vs.vSyncFreq.Denominator;
            if (den != 0 && num != 0)
                mHz = (uint)Math.Round((double)num / den * 1000.0);

            map[mode.id] = (w, h, mHz);
        }

        return map;
    }

    /// <summary>
    /// Applies scaling to all targets on all paths. No-op when mode is <see cref="NvidiaScalingMode.Unchanged"/> or NVAPI is unavailable.
    /// </summary>
    public void ApplyScaling(NvidiaScalingMode mode)
    {
        if (mode == NvidiaScalingMode.Unchanged)
            return;

        var native = Map(mode);
        if (native is null)
            return;

        NvAPIWrapper.Native.Interfaces.Display.IPathInfo[]? paths = null;
        lock (_lock)
        {
            EnsureInit();
            if (!_initialized)
                return;

            paths = NvAPIWrapper.Native.DisplayApi.GetDisplayConfig();
        }

        if (paths is null)
            return;

        try
        {
            var anyNvidiaTarget = false;
            var allAlreadyDesired = true;
            foreach (var path in paths)
            {
                foreach (var target in path.TargetsInfo)
                {
                    if (target is not PathTargetInfo pti)
                        continue;
                    anyNvidiaTarget = true;
                    if (pti.Scaling != native.Value)
                        allAlreadyDesired = false;
                }
            }

            if (!anyNvidiaTarget || allAlreadyDesired)
                return;

            foreach (var path in paths)
            {
                foreach (var target in path.TargetsInfo)
                {
                    if (target is PathTargetInfo pti)
                        pti.Scaling = native.Value;
                }
            }

            lock (_lock)
            {
                if (_initialized)
                    NvAPIWrapper.Native.DisplayApi.SetDisplayConfig(paths, DisplayConfigFlags.None);
            }
        }
        catch
        {
            // NVAPI can fail if no NVIDIA GPU drives the display or during mode-set.
        }
        finally
        {
            foreach (var p in paths)
            {
                if (p is IDisposable d)
                    d.Dispose();
            }
        }
    }

    private void EnsureInit()
    {
        if (_initialized || _unavailable)
            return;

        try
        {
            NVIDIA.Initialize();
            _initialized = true;
        }
        catch
        {
            _unavailable = true;
        }
    }

    private static Scaling? Map(NvidiaScalingMode mode) =>
        mode switch
        {
            NvidiaScalingMode.Default => Scaling.Default,
            NvidiaScalingMode.ToNative => Scaling.ToNative,
            NvidiaScalingMode.ToAspectScanOutToNative => Scaling.ToAspectScanOutToNative,
            NvidiaScalingMode.GPUScanOutToNative => Scaling.GPUScanOutToNative,
            NvidiaScalingMode.ToAspectScanOutToClosest => Scaling.ToAspectScanOutToClosest,
            NvidiaScalingMode.GPUScanOutToClosest => Scaling.GPUScanOutToClosest,
            NvidiaScalingMode.ToClosest => Scaling.ToClosest,
            NvidiaScalingMode.Customized => Scaling.Customized,
            _ => null
        };
}
