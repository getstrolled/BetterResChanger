using System.Windows;
using BetterResChanger.Services;

namespace BetterResChanger.Dialogs;

public partial class NvidiaRecommendDialog : Window
{
    public bool EnablePreferNvidia { get; private set; }

    public NvidiaRecommendDialog()
    {
        InitializeComponent();
        Icon = AppIconLoader.LoadBestImage();
    }

    private void YesBtn_OnClick(object sender, RoutedEventArgs e)
    {
        EnablePreferNvidia = true;
        DialogResult = true;
        Close();
    }

    private void NotNowBtn_OnClick(object sender, RoutedEventArgs e)
    {
        EnablePreferNvidia = false;
        DialogResult = false;
        Close();
    }
}
