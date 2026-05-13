using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using BetterResChanger.Core;
using BetterResChanger.Core.Models;
using BetterResChanger.Core.Services;
using BetterResChanger.Dialogs;
using BetterResChanger.Services;
using BetterResChanger.ViewModels;
using Hardcodet.Wpf.TaskbarNotification;

namespace BetterResChanger;

public partial class App : Application
{
    private const string SingleInstanceMutexName = "BetterResChanger_SingleInstance_Mutex";
    private const string ActivationEventName = "Local\\BetterResChanger_ActivateUi_v1";
    private Mutex? _singleInstanceMutex;
    private EventWaitHandle? _activateEvent;
    private RegisteredWaitHandle? _activationWait;

    private DisplayConfigService? _display;
    private NvapiScalingService? _nvapi;
    private ConfigRepository? _repo;
    private AppState? _state;
    private PresetSwitchCoordinator? _coordinator;
    private ProcessWatchService? _watcher;
    private HotkeyHost? _hotkeys;
    private TaskbarIcon? _tray;
    private ResourceDictionary? _themeDictionary;
    private MainViewModel? _mainViewModel;

    internal AppState State => _state ?? throw new InvalidOperationException("App not initialized.");

    public bool ShutdownRequested { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        var instanceMutex = new Mutex(true, SingleInstanceMutexName, out var createdNew);
        if (!createdNew)
        {
            instanceMutex.Dispose();
            TrySignalFirstInstanceToShow();
            Shutdown();
            return;
        }

        _singleInstanceMutex = instanceMutex;
        try
        {
            _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivationEventName, out _);
        }
        catch
        {
            _activateEvent = null;
        }

        base.OnStartup(e);

        if (_activateEvent is not null)
        {
            _activationWait = ThreadPool.RegisterWaitForSingleObject(
                _activateEvent,
                OnSecondInstanceRequested,
                null,
                Timeout.Infinite,
                false);
        }

        var trayOnly = ShouldStartInTrayOnly(e.Args);

        _display = new DisplayConfigService();
        _nvapi = new NvapiScalingService();
        _repo = new ConfigRepository();
        var cfg = _repo.LoadOrCreate(_display);
        _state = new AppState(_repo, cfg);
        _coordinator = new PresetSwitchCoordinator(_display, _nvapi, () => _state.Config);

        ApplyTheme(_state.Config.Theme);

        var main = new MainWindow();
        _mainViewModel = new MainViewModel(
            _state,
            _display,
            _coordinator,
            _nvapi.IsDriverPresent,
            RefreshHotkeys,
            () => ApplyTheme(_state.Config.Theme));
        main.DataContext = _mainViewModel;
        MainWindow = main;

        if (trayOnly)
        {
            main.ShowInTaskbar = false;
            void OnFirstLoad(object? sender, RoutedEventArgs args)
            {
                main.Loaded -= OnFirstLoad;
                main.Hide();
            }

            main.Loaded += OnFirstLoad;
        }
        else
        {
            main.ShowInTaskbar = true;
        }

        main.Show();

        if (!trayOnly)
        {
            main.Visibility = Visibility.Visible;
            main.WindowState = WindowState.Normal;
            main.ShowInTaskbar = true;
            main.Activate();
            TryShowNvidiaRecommend();
        }

        main.Closing += (_, args) =>
        {
            if (!ShutdownRequested)
            {
                args.Cancel = true;
                main.Hide();
            }
        };

        _hotkeys = new HotkeyHost();
        RefreshHotkeys();
        _hotkeys.HotkeyPressed += id =>
        {
            Dispatcher.Invoke(() =>
            {
                try
                {
                    if (id == HotkeyHost.HotkeySlot1 && !string.IsNullOrEmpty(_state!.Config.Slot1PresetId))
                        _coordinator!.ApplyPresetById(_state.Config.Slot1PresetId);
                    else if (id == HotkeyHost.HotkeySlot2 && !string.IsNullOrEmpty(_state.Config.Slot2PresetId))
                        _coordinator.ApplyPresetById(_state.Config.Slot2PresetId);
                    else if (id == HotkeyHost.HotkeyDefault && !string.IsNullOrEmpty(_state.Config.DefaultPresetId))
                        _coordinator.ApplyPresetById(_state.Config.DefaultPresetId);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Display change failed", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            });
        };

        _watcher = new ProcessWatchService(_coordinator, () => _state.Config);
        _watcher.Start();

        _tray = new TaskbarIcon
        {
            ToolTipText = "BetterResChanger",
            IconSource = AppIconLoader.LoadBestImage()
        };
        _tray.TrayMouseDoubleClick += (_, _) => Dispatcher.Invoke(ShowSettings);
        _tray.TrayContextMenuOpen += (_, _) => BuildTrayMenu();
        BuildTrayMenu();
    }

    private void TryShowNvidiaRecommend()
    {
        if (_state is null || _nvapi is null || _repo is null || _mainViewModel is null || MainWindow is null)
            return;
        if (_state.Config.NvidiaOptimizationTipShown || !_nvapi.IsDriverPresent)
            return;

        var dlg = new NvidiaRecommendDialog { Owner = MainWindow };
        dlg.ShowDialog();
        try
        {
            if (dlg.EnablePreferNvidia)
                _state.Config.PreferNvidiaTopologyApply = true;
        }
        finally
        {
            _state.Config.NvidiaOptimizationTipShown = true;
            _repo.Save(_state.Config);
            _mainViewModel.RefreshFromConfig();
        }
    }

    private void ShowSettings()
    {
        if (MainWindow is null)
            return;
        TryShowNvidiaRecommend();
        MainWindow.ShowInTaskbar = true;
        MainWindow.Show();
        MainWindow.WindowState = WindowState.Normal;
        MainWindow.Activate();
    }

    private void BuildTrayMenu()
    {
        if (_tray is null || _state is null || _coordinator is null)
            return;

        var cm = new ContextMenu();
        cm.Items.Add(MenuItem("Open settings", ShowSettings));
        cm.Items.Add(new Separator());
        cm.Items.Add(MenuItem(TrayLabel("Slot 1", _state.Config.Slot1PresetId), () => SafeApply(_state.Config.Slot1PresetId)));
        cm.Items.Add(MenuItem(TrayLabel("Slot 2", _state.Config.Slot2PresetId), () => SafeApply(_state.Config.Slot2PresetId)));
        cm.Items.Add(MenuItem(TrayLabel("Default", _state.Config.DefaultPresetId), () => SafeApply(_state.Config.DefaultPresetId)));
        cm.Items.Add(new Separator());
        cm.Items.Add(MenuItem("Exit", ExitApp));
        _tray.ContextMenu = cm;
    }

    private string TrayLabel(string prefix, string presetId)
    {
        var name = _state!.Config.Presets.FirstOrDefault(p => p.Id == presetId)?.Name;
        return string.IsNullOrEmpty(name) ? prefix : $"{prefix}: {name}";
    }

    private void SafeApply(string? id)
    {
        if (string.IsNullOrEmpty(id))
            return;
        try
        {
            _coordinator!.ApplyPresetById(id);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Display change failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static MenuItem MenuItem(string header, Action onClick)
    {
        var mi = new MenuItem { Header = header };
        mi.Click += (_, _) => onClick();
        return mi;
    }

    private void ExitApp()
    {
        ShutdownRequested = true;
        if (MainWindow?.DataContext is MainViewModel vm)
            vm.PersistQuiet();
        Shutdown();
    }

    private void RefreshHotkeys()
    {
        if (_hotkeys is null || _state is null)
            return;
        _hotkeys.SetBindings(_state.Config.HotkeySlot1, _state.Config.HotkeySlot2, _state.Config.HotkeyDefault);
    }

    private void ApplyTheme(UiTheme theme)
    {
        var path = theme == UiTheme.Light ? "Themes/Theme.Light.xaml" : "Themes/Theme.Dark.xaml";
        var rd = new ResourceDictionary { Source = new Uri(path, UriKind.Relative) };
        if (_themeDictionary is not null)
            Resources.MergedDictionaries.Remove(_themeDictionary);
        _themeDictionary = rd;
        Resources.MergedDictionaries.Insert(0, rd);
        if (MainWindow is MainWindow mw)
            mw.RefreshTitleChrome();
    }

    private static bool ShouldStartInTrayOnly(string[] args)
    {
        static string N(string? a) => (a ?? string.Empty).Trim();

        if (args.Any(a =>
                string.Equals(N(a), "--show", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(N(a), "-show", StringComparison.OrdinalIgnoreCase)))
            return false;

        return args.Any(a =>
            string.Equals(N(a), "--tray", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(N(a), "-tray", StringComparison.OrdinalIgnoreCase));
    }

    private static void TrySignalFirstInstanceToShow()
    {
        for (var i = 0; i < 50; i++)
        {
            try
            {
                using var ev = EventWaitHandle.OpenExisting(ActivationEventName);
                ev.Set();
                Thread.Sleep(60);
                return;
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                Thread.Sleep(20);
            }
        }

        SingleInstanceActivator.TryBringExistingToFront();
    }

    private void OnSecondInstanceRequested(object? state, bool timedOut)
    {
        if (timedOut || ShutdownRequested)
            return;
        _ = Dispatcher.BeginInvoke(new Action(ShowSettings));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            if (MainWindow?.DataContext is MainViewModel vm)
                vm.PersistQuiet();
        }
        catch
        {
            // ignore
        }

        _watcher?.Dispose();
        _hotkeys?.Dispose();
        _tray?.Dispose();
        _nvapi?.Dispose();

        _activationWait?.Unregister(null);
        _activationWait = null;
        _activateEvent?.Dispose();
        _activateEvent = null;

        try
        {
            _singleInstanceMutex?.ReleaseMutex();
        }
        catch
        {
            // ignore
        }

        _singleInstanceMutex?.Dispose();
        _singleInstanceMutex = null;
        base.OnExit(e);
    }
}
