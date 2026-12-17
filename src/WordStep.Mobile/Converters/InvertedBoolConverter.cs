using System.Globalization;

namespace WordStep.Mobile.Converters;

/// <summary>
/// Inverts a boolean value for XAML visibility and enabled state bindings.
/// </summary>
public sealed class InvertedBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is bool b ? !b : true;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is bool b ? !b : false;
}
