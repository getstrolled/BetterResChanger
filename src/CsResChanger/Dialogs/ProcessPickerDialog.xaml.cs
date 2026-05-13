using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BetterResChanger.Services;

namespace BetterResChanger.Dialogs;

public partial class ProcessPickerDialog : Window
{
    public string? SelectedExecutable { get; private set; }

    public ProcessPickerDialog()
    {
        InitializeComponent();
        Icon = AppIconLoader.LoadBestImage();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var (win, other) = RunningProcessCatalog.GetGrouped();
        WindowsList.ItemsSource = win;
        OtherList.ItemsSource = other;
        WindowsList.DisplayMemberPath = nameof(RunningProcessEntry.DisplayLabel);
        OtherList.DisplayMemberPath = nameof(RunningProcessEntry.DisplayLabel);
    }

    private void List_OnMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListBox lb && lb.SelectedItem is RunningProcessEntry ent)
        {
            SelectedExecutable = ent.ExecutableFileName;
            DialogResult = true;
            Close();
        }
    }

    private void Ok_OnClick(object sender, RoutedEventArgs e)
    {
        if (WindowsList.SelectedItem is RunningProcessEntry w)
        {
            SelectedExecutable = w.ExecutableFileName;
            DialogResult = true;
            Close();
            return;
        }

        if (OtherList.SelectedItem is RunningProcessEntry o)
        {
            SelectedExecutable = o.ExecutableFileName;
            DialogResult = true;
            Close();
            return;
        }

        MessageBox.Show(this, "Select a process from either list.", "Process picker", MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void Cancel_OnClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
