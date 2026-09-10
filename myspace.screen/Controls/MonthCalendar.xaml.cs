using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

namespace myspace.screen.Controls;

public partial class MonthCalendar : UserControl, INotifyPropertyChanged
{
    private DateTime _displayMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime? _selectedDate = DateTime.Today;

    public MonthCalendar()
    {
        InitializeComponent();
        RebuildMonth();
    }

    public ObservableCollection<CalendarDay> Days { get; } = [];
    public IReadOnlyList<string> WeekDays { get; } = ["SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT"];
    public string MonthName => _displayMonth.ToString("MMMM", CultureInfo.InvariantCulture).ToUpperInvariant();
    public string YearText => _displayMonth.Year.ToString(CultureInfo.InvariantCulture);
    public event PropertyChangedEventHandler? PropertyChanged;

    private void PreviousMonth_Click(object sender, RoutedEventArgs e)
    {
        _displayMonth = _displayMonth.AddMonths(-1);
        RebuildMonth();
    }

    private void NextMonth_Click(object sender, RoutedEventArgs e)
    {
        _displayMonth = _displayMonth.AddMonths(1);
        RebuildMonth();
    }

    private void Day_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: DateTime date }) return;
        _selectedDate = date;
        if (date.Month != _displayMonth.Month || date.Year != _displayMonth.Year)
            _displayMonth = new DateTime(date.Year, date.Month, 1);
        RebuildMonth();
    }

    private void RebuildMonth()
    {
        Days.Clear();
        var firstVisibleDay = _displayMonth.AddDays(-(int)_displayMonth.DayOfWeek);

        for (var offset = 0; offset < 42; offset++)
        {
            var date = firstVisibleDay.AddDays(offset);
            Days.Add(new CalendarDay(
                date,
                date.Month == _displayMonth.Month && date.Year == _displayMonth.Year,
                date.Date == DateTime.Today,
                date.Date == _selectedDate?.Date));
        }

        OnPropertyChanged(nameof(MonthName));
        OnPropertyChanged(nameof(YearText));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
