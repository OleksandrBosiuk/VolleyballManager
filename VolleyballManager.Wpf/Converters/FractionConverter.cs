using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace VolleyballManager.Wpf.Converters;

/// <summary>
/// Turns a fraction of a column (0.5 = half) into pixels: fraction × column width.
/// Used to place calendar blocks side by side when events overlap.
/// Parameter "left" adds a small gap on the left, "width" leaves a small gap between blocks.
/// </summary>
public class FractionConverter : IMultiValueConverter
{
    private const double Gap = 2;

    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Length < 2 || values[0] is not double fraction || values[1] is not double width)
        {
            return 0.0;
        }

        double pixels = fraction * width;
        return parameter as string == "width"
            ? Math.Max(0, pixels - 2 * Gap)
            : pixels + Gap;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
