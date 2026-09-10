namespace myspace.screen.Controls;

public sealed record CalendarDay(DateTime Date, bool IsCurrentMonth, bool IsToday, bool IsSelected)
{
    public string DayNumber => Date.Day.ToString();
}
