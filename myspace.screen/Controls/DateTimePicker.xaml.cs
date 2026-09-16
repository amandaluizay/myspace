using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace myspace.screen.Controls;

public partial class DateTimePicker : UserControl
{
    public static readonly DependencyProperty SelectedDateTimeProperty = DependencyProperty.Register(
        nameof(SelectedDateTime),
        typeof(DateTime?),
        typeof(DateTimePicker),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedDateTimeChanged));

    private bool _syncing;

    public DateTimePicker()
    {
        InitializeComponent();
        HourPart.ItemsSource = Enumerable.Range(0, 24).Select(value => value.ToString("00", CultureInfo.InvariantCulture));
        MinutePart.ItemsSource = Enumerable.Range(0, 60).Select(value => value.ToString("00", CultureInfo.InvariantCulture));
        HourPart.Text = "09";
        MinutePart.Text = "00";
    }

    public DateTime? SelectedDateTime
    {
        get => (DateTime?)GetValue(SelectedDateTimeProperty);
        set => SetValue(SelectedDateTimeProperty, value);
    }

    private static void OnSelectedDateTimeChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        if (dependencyObject is not DateTimePicker picker || picker._syncing)
            return;

        picker._syncing = true;
        var value = (DateTime?)e.NewValue;
        picker.DatePart.SelectedDate = value?.Date;
        if (value.HasValue)
        {
            picker.HourPart.Text = value.Value.Hour.ToString("00", CultureInfo.InvariantCulture);
            picker.MinutePart.Text = value.Value.Minute.ToString("00", CultureInfo.InvariantCulture);
        }
        picker._syncing = false;
    }

    private void DatePart_SelectedDateChanged(object? sender, EventArgs e) => UpdateSelectedDateTime();

    private void TimePart_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateSelectedDateTime();

    private void TimePart_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) => UpdateSelectedDateTime();

    private void TimePart_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            UpdateSelectedDateTime();
    }

    private void TimePart_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not ComboBox comboBox || comboBox.Items.Count == 0)
            return;

        var current = comboBox.SelectedIndex;
        if (current < 0 && int.TryParse(comboBox.Text, out var typedValue))
            current = Math.Clamp(typedValue, 0, comboBox.Items.Count - 1);
        if (current < 0)
            current = 0;

        comboBox.SelectedIndex = Math.Clamp(current + (e.Delta < 0 ? 1 : -1), 0, comboBox.Items.Count - 1);
        e.Handled = true;
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        _syncing = true;
        DatePart.SelectedDate = null;
        HourPart.Text = "09";
        MinutePart.Text = "00";
        _syncing = false;
        SetCurrentValue(SelectedDateTimeProperty, null);
    }

    private void UpdateSelectedDateTime()
    {
        if (_syncing || !DatePart.SelectedDate.HasValue)
            return;

        if (!int.TryParse(HourPart.Text, out var hour) || hour is < 0 or > 23 ||
            !int.TryParse(MinutePart.Text, out var minute) || minute is < 0 or > 59)
            return;

        _syncing = true;
        SetCurrentValue(SelectedDateTimeProperty, DatePart.SelectedDate.Value.Date.AddHours(hour).AddMinutes(minute));
        HourPart.Text = hour.ToString("00", CultureInfo.InvariantCulture);
        MinutePart.Text = minute.ToString("00", CultureInfo.InvariantCulture);
        _syncing = false;
    }
}
