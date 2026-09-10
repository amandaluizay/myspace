using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace myspace.screen.Converters;

public sealed class AlternationIndexToBrushConverter : IValueConverter
{
    private static readonly Brush[] Palette =
    {
        Create("#FF89D2A3"),
        Create("#FFB5E8A4"),
        Create("#FFFFC8C4"),
        Create("#FFFFB0C4"),
        Create("#FFFF97C4"),
        Create("#FF26FFE6")
    };

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var index = value is int current ? current : 0;
        return Palette[Math.Abs(index) % Palette.Length];
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;

    private static Brush Create(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }
}
