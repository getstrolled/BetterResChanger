using System.Windows;
using System.Windows.Input;
using BetterResChanger.Core.Models;
using BetterResChanger.Services;
using BetterResChanger.ViewModels;

namespace BetterResChanger;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Icon = AppIconLoader.LoadBestImage();
        SourceInitialized += (_, _) => RefreshTitleChrome();
    }

    /// <summary>Re-applies DWM caption colors from the active app theme dictionary.</summary>
    public void RefreshTitleChrome()
    {
        if (DataContext is MainViewModel vm)
            TitleBarThemeService.Apply(this, vm.SelectedTheme);
        else
            TitleBarThemeService.Apply(this, UiTheme.Dark);
    }

    private void HotkeyBox_OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not FrameworkElement fe || DataContext is not MainViewModel vm)
            return;

        if (e.Key == Key.Tab)
            return;

        var which = fe.Tag as string ?? "1";
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
            return;

        vm.CaptureHotkey(which, key, Keyboard.Modifiers);
        e.Handled = true;
    }
}
