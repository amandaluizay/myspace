using System.Globalization;
using System.Windows.Data;
using myspace.domain.enums;
using myspace.screen.Configuration;

namespace myspace.screen.Converters;

public sealed class TaskTopicToAssetConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is ETaskTopic topic ? VisualAssets.GetTopicIcon(topic) : VisualAssets.OtherIcon;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
