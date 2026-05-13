using System.Globalization;
using System.Windows;
using System.Windows.Data;
using BetterResChanger.ViewModels;

namespace BetterResChanger.Converters;

/// <summary>Visible when bound <see cref="SettingsSection"/> matches ConverterParameter (enum name).</summary>
public sealed class SectionToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not SettingsSection current || parameter is not string name)
            return Visibility.Collapsed;
        if (!Enum.TryParse<SettingsSection>(name, ignoreCase: true, out var want))
            return Visibility.Collapsed;
        return current == want ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
