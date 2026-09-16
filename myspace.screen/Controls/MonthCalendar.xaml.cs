using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using myspace.database.entities;

namespace myspace.screen.Controls;

public partial class MonthCalendar : UserControl, INotifyPropertyChanged
{
    public static readonly DependencyProperty TasksProperty = DependencyProperty.Register(
        nameof(Tasks),
        typeof(IEnumerable<PersonalTask>),
        typeof(MonthCalendar),
        new PropertyMetadata(null, OnTasksChanged));

    private DateTime _displayMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime? _selectedDate = DateTime.Today;
    private INotifyCollectionChanged? _observedTasks;

    public MonthCalendar()
    {
        InitializeComponent();
        RebuildMonth();
    }

    public ObservableCollection<CalendarDay> Days { get; } = [];
    public IReadOnlyList<string> WeekDays { get; } = ["SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT"];
    public string MonthName => _displayMonth.ToString("MMMM", CultureInfo.InvariantCulture).ToUpperInvariant();
    public string YearText => _displayMonth.Year.ToString(CultureInfo.InvariantCulture);
    public DateTime DisplayMonth => _displayMonth;
    public IEnumerable<PersonalTask>? Tasks
    {
        get => (IEnumerable<PersonalTask>?)GetValue(TasksProperty);
        set => SetValue(TasksProperty, value);
    }
    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler<DateTime>? DisplayMonthChanged;
    public event EventHandler<DateTime>? DaySelected;
    public event EventHandler<DateTime>? DayDoubleClicked;

    private void PreviousMonth_Click(object sender, RoutedEventArgs e)
    {
        _displayMonth = _displayMonth.AddMonths(-1);
        RebuildMonth();
        DisplayMonthChanged?.Invoke(this, _displayMonth);
    }

    private void NextMonth_Click(object sender, RoutedEventArgs e)
    {
        _displayMonth = _displayMonth.AddMonths(1);
        RebuildMonth();
        DisplayMonthChanged?.Invoke(this, _displayMonth);
    }

    private void Day_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: DateTime date }) return;
        SelectDate(date);
        DaySelected?.Invoke(this, date);
    }

    private void Day_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount != 2 || sender is not Button { Tag: DateTime date })
            return;

        SelectDate(date);
        DayDoubleClicked?.Invoke(this, date);
        e.Handled = true;
    }

    private void SelectDate(DateTime date)
    {
        _selectedDate = date;
        if (date.Month != _displayMonth.Month || date.Year != _displayMonth.Year)
        {
            _displayMonth = new DateTime(date.Year, date.Month, 1);
            DisplayMonthChanged?.Invoke(this, _displayMonth);
        }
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
                date.Date == _selectedDate?.Date,
                GetTasksForDate(date)));
        }

        OnPropertyChanged(nameof(MonthName));
        OnPropertyChanged(nameof(YearText));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private static void OnTasksChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        if (dependencyObject is not MonthCalendar calendar)
            return;

        if (calendar._observedTasks is not null)
            calendar._observedTasks.CollectionChanged -= calendar.Tasks_CollectionChanged;

        calendar._observedTasks = e.NewValue as INotifyCollectionChanged;
        if (calendar._observedTasks is not null)
            calendar._observedTasks.CollectionChanged += calendar.Tasks_CollectionChanged;

        calendar.RebuildMonth();
    }

    private void Tasks_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => RebuildMonth();

    private IReadOnlyList<CalendarTaskPreview> GetTasksForDate(DateTime date)
    {
        if (Tasks is null)
            return [];

        var previews = new List<CalendarTaskPreview>();
        foreach (var task in Tasks)
        {
            DateTime? matchingTime = null;
            if (task.StartTimestamp?.Date == date.Date)
                matchingTime = task.StartTimestamp;
            else if (task.LimitTimestamp?.Date == date.Date)
                matchingTime = task.LimitTimestamp;
            else if (task.EndTimestamp?.Date == date.Date)
                matchingTime = task.EndTimestamp;

            if (matchingTime.HasValue)
                previews.Add(new CalendarTaskPreview(task.Name, matchingTime.Value.ToString("HH:mm", CultureInfo.InvariantCulture)));
        }

        return previews
            .OrderBy(task => task.TimeText, StringComparer.Ordinal)
            .ThenBy(task => task.Name, StringComparer.Ordinal)
            .ToArray();
    }
}
