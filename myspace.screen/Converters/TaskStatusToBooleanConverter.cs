using System.Globalization;
using System.Windows.Data;
using myspace.domain.enums;

namespace myspace.screen.Converters;

public sealed class TaskStatusToBooleanConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is ETaskStatus.Completed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
