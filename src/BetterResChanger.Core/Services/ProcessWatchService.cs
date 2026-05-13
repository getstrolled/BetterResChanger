using System.Diagnostics;
using BetterResChanger.Core.Models;

namespace BetterResChanger.Core.Services;

/// <summary>
/// Polls for configured processes and applies/restores presets. First matching rule wins.
/// </summary>
public sealed class ProcessWatchService : IDisposable
{
    private readonly PresetSwitchCoordinator _coordinator;
    private readonly Func<AppConfig> _getConfig;
    private readonly TimeSpan _interval;
    private CancellationTokenSource? _cts;
    private Task? _loop;
    private string? _lastAppliedFromRule;

    public ProcessWatchService(
        PresetSwitchCoordinator coordinator,
        Func<AppConfig> getConfig,
        TimeSpan? pollInterval = null)
    {
        _coordinator = coordinator;
        _getConfig = getConfig;
        _interval = pollInterval ?? TimeSpan.FromSeconds(1);
    }

    public void Start()
    {
        Stop();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        _loop = Task.Run(() => RunLoop(token), token);
    }

    public void Stop()
    {
        try
        {
            _cts?.Cancel();
            _loop?.Wait(TimeSpan.FromSeconds(2));
        }
        catch
        {
            // ignore
        }

        _cts?.Dispose();
        _cts = null;
        _loop = null;
    }

    private async Task RunLoop(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                Tick();
            }
            catch
            {
                // avoid crashing background loop
            }

            try
            {
                await Task.Delay(_interval, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private void Tick()
    {
        var cfg = _getConfig();
        if (cfg.ProcessRules.Count == 0)
        {
            ClearRuleIfNeeded(cfg);
            return;
        }

        string? matchedPreset = null;
        foreach (var rule in cfg.ProcessRules)
        {
            if (string.IsNullOrWhiteSpace(rule.ProcessName) || string.IsNullOrWhiteSpace(rule.WhileRunningPresetId))
                continue;

            var name = NormalizeProcessName(rule.ProcessName);
            if (IsProcessRunning(name))
            {
                matchedPreset = rule.WhileRunningPresetId;
                break;
            }
        }

        if (matchedPreset is not null)
        {
            if (_lastAppliedFromRule != matchedPreset)
            {
                _coordinator.ApplyPresetById(matchedPreset);
                _lastAppliedFromRule = matchedPreset;
            }
        }
        else
        {
            ClearRuleIfNeeded(cfg);
        }
    }

    private void ClearRuleIfNeeded(AppConfig cfg)
    {
        if (_lastAppliedFromRule is null)
            return;

        _lastAppliedFromRule = null;
        if (!string.IsNullOrEmpty(cfg.DefaultPresetId))
            _coordinator.ApplyPresetById(cfg.DefaultPresetId);
    }

    private static string NormalizeProcessName(string input)
    {
        var s = input.Trim();
        if (s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            return s[..^4];
        return Path.GetFileNameWithoutExtension(s);
    }

    private static bool IsProcessRunning(string processNameWithoutExtension)
    {
        try
        {
            return Process.GetProcessesByName(processNameWithoutExtension).Length > 0;
        }
        catch
        {
            return false;
        }
    }

    public void Dispose() => Stop();
}
