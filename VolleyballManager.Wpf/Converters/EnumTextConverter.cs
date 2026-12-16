using System.Globalization;
using System.Windows.Data;

namespace VolleyballManager.Wpf.Converters;

/// <summary>Shows an enum value as readable text: AttendanceState.Waitlist -> "On waitlist".</summary>
public class EnumTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Texts.For(value);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
