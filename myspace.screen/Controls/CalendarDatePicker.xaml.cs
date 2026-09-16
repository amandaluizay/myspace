using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace myspace.screen.Controls;

public partial class CalendarDatePicker : UserControl
{
    public static readonly DependencyProperty SelectedDateProperty = DependencyProperty.Register(
        nameof(SelectedDate),
        typeof(DateTime?),
        typeof(CalendarDatePicker),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedDateChanged));

    private bool _syncing;

    public CalendarDatePicker()
    {
        InitializeComponent();
    }

    public DateTime? SelectedDate
    {
        get => (DateTime?)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    public event EventHandler? SelectedDateChanged;

    private static void OnSelectedDateChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        if (dependencyObject is not CalendarDatePicker picker || picker._syncing)
            return;

        picker._syncing = true;
        picker.CalendarPart.SelectedDate = ((DateTime?)e.NewValue)?.Date;
        picker.UpdatePresentation();
        picker._syncing = false;
        picker.SelectedDateChanged?.Invoke(picker, EventArgs.Empty);
    }

    private void CalendarButton_Click(object sender, RoutedEventArgs e)
    {
        CalendarPart.DisplayDate = SelectedDate ?? DateTime.Today;
        CalendarPopup.IsOpen = true;
    }

    private void CalendarPart_SelectedDatesChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_syncing || !CalendarPart.SelectedDate.HasValue)
            return;

        _syncing = true;
        SetCurrentValue(SelectedDateProperty, CalendarPart.SelectedDate.Value.Date);
        UpdatePresentation();
        CalendarPopup.IsOpen = false;
        _syncing = false;
        SelectedDateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdatePresentation()
    {
        CalendarButton.Background = SelectedDate.HasValue
            ? (System.Windows.Media.Brush)FindResource("PinkBrush")
            : (System.Windows.Media.Brush)FindResource("SurfaceBrush");
        CalendarButton.ToolTip = SelectedDate.HasValue
            ? SelectedDate.Value.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)
            : "Choose start date";
    }
}
