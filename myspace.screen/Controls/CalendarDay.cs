namespace myspace.screen.Controls;

public sealed record CalendarTaskPreview(string Name, string TimeText);

public sealed record CalendarDay(
    DateTime Date,
    bool IsCurrentMonth,
    bool IsToday,
    bool IsSelected,
    IReadOnlyList<CalendarTaskPreview> Tasks)
{
    public string DayNumber => Date.Day.ToString();
    public bool HasTasks => Tasks.Count > 0;
}
