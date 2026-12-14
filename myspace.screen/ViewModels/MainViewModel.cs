using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using myspace.application.helpers;
using myspace.application.interfaces;
using myspace.database.entities;
using myspace.domain.enums;
using myspace.screen.Services;

namespace myspace.screen.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly NotificationScheduler _notificationScheduler;
    private readonly List<AsyncCommand> _commands = [];
    private string _summary = "Loading your tasks…";
    private string _feedback = "";
    private bool _feedbackIsSuccess;
    private string _listTitle = "";
    private bool _busy;
    private bool _showList;
    private bool _showEditor;
    private ETaskType _taskType = ETaskType.Casual;
    private ETaskTopic _topic = ETaskTopic.Other;
    private string _recurrenceHour = "09";
    private string _recurrenceMinute = "00";
    private DateTime? _startDateTime;
    private DateTime? _endDateTime;
    private DateTime? _deadlineDateTime;
    private DateTime? _editorOpenedAt;
    private DateTime? _calendarMonth;
    private int _loadVersion;
    private CancellationTokenSource? _feedbackDismissCancellation;
    private Func<IPersonalTaskService, Task<IEnumerable<PersonalTask>>>? _query;

    public MainViewModel(
        IServiceScopeFactory scopeFactory,
        NotificationScheduler notificationScheduler)
    {
        _scopeFactory = scopeFactory;
        _notificationScheduler = notificationScheduler;
        TodayCommand = Command(() => LoadAsync("Today's tasks", service => service.GetTodayTasksAsync(CancellationToken.None)));
        PendingCommand = Command(() => LoadAsync("Today's pending tasks", service => service.GetTodayPendingTasksAsync(CancellationToken.None)));
        WindowCommand = Command(() => LoadAsync(SelectedWindow == EWindowPeriod.ThisWeek ? "This week" : "Last week", service => service.GetWindowTasksAsync(SelectedWindow, CancellationToken.None)));
        NextCommand = Command(() => LoadAsync($"Next {(int)SelectedNextPeriod} days", service => service.GetNextPeriodTasksAsync(SelectedNextPeriod, CancellationToken.None)));
        AddCommand = Command(() => { OpenAddTask(); return Task.CompletedTask; });
        CancelCommand = Command(() => { ShowEditor = false; Feedback = ""; return Task.CompletedTask; });
        SaveCommand = Command(SaveAsync);

        RecurrenceDays =
        [
            new(ECronWeekday.Sunday, "Sun"),
            new(ECronWeekday.Monday, "Mon"),
            new(ECronWeekday.Tuesday, "Tue"),
            new(ECronWeekday.Wednesday, "Wed"),
            new(ECronWeekday.Thursday, "Thu"),
            new(ECronWeekday.Friday, "Fri"),
            new(ECronWeekday.Saturday, "Sat")
        ];
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public string Summary { get => _summary; private set => Set(ref _summary, value); }
    public string Feedback
    {
        get => _feedback;
        private set
        {
            if (_feedback == value) return;
            _feedback = value;
            Changed();
            Changed(nameof(HasFeedback));
            ScheduleFeedbackDismissal(value);
        }
    }
    public bool HasFeedback => !string.IsNullOrWhiteSpace(Feedback);
    public bool FeedbackIsSuccess { get => _feedbackIsSuccess; private set => Set(ref _feedbackIsSuccess, value); }
    public string ListTitle { get => _listTitle; private set => Set(ref _listTitle, value); }
    public bool ShowList { get => _showList; private set => Set(ref _showList, value); }
    public bool ShowEditor { get => _showEditor; private set => Set(ref _showEditor, value); }
    public bool IsReady => !_busy;
    public ObservableCollection<PersonalTask> Tasks { get; } = [];
    public ObservableCollection<PersonalTask> TodayTasks { get; } = [];
    public ObservableCollection<PersonalTask> CalendarTasks { get; } = [];
    public EWindowPeriod[] WindowPeriods { get; } = [EWindowPeriod.ThisWeek, EWindowPeriod.LastWeek];
    public ENextPeriod[] NextPeriods { get; } = Enum.GetValues<ENextPeriod>();
    public ETaskType[] TaskTypes { get; } = Enum.GetValues<ETaskType>();
    public ETaskTopic[] Topics { get; } = Enum.GetValues<ETaskTopic>();
    public string[] Hours { get; } = Enumerable.Range(0, 24).Select(value => value.ToString("00")).ToArray();
    public string[] Minutes { get; } = Enumerable.Range(0, 60).Select(value => value.ToString("00")).ToArray();
    public ObservableCollection<WeekdayOption> RecurrenceDays { get; }
    public EWindowPeriod SelectedWindow { get; set; } = EWindowPeriod.ThisWeek;
    public ENextPeriod SelectedNextPeriod { get; set; } = ENextPeriod.Week;
    public string TaskName { get; set; } = "";
    public string Description { get; set; } = "";
    public ETaskType TaskType
    {
        get => _taskType;
        set
        {
            if (!Set(ref _taskType, value)) return;
            Changed(nameof(IsCurrentTask));
        }
    }
    public bool IsCurrentTask => TaskType == ETaskType.Current;
    public ETaskTopic Topic { get => _topic; set => Set(ref _topic, value); }
    public string RecurrenceHour { get => _recurrenceHour; set => Set(ref _recurrenceHour, value); }
    public string RecurrenceMinute { get => _recurrenceMinute; set => Set(ref _recurrenceMinute, value); }
    public DateTime? StartDateTime { get => _startDateTime; set => Set(ref _startDateTime, value); }
    public DateTime? EndDateTime { get => _endDateTime; set => Set(ref _endDateTime, value); }
    public DateTime? DeadlineDateTime { get => _deadlineDateTime; set => Set(ref _deadlineDateTime, value); }
    public DateTime? EditorOpenedAt { get => _editorOpenedAt; private set => Set(ref _editorOpenedAt, value); }
    public string Notes { get; set; } = "";
    public AsyncCommand TodayCommand { get; }
    public AsyncCommand PendingCommand { get; }
    public AsyncCommand WindowCommand { get; }
    public AsyncCommand NextCommand { get; }
    public AsyncCommand AddCommand { get; }
    public AsyncCommand CancelCommand { get; }
    public AsyncCommand SaveCommand { get; }

    private AsyncCommand Command(Func<Task> action)
    {
        var command = new AsyncCommand(() => RunAsync(action), () => !_busy);
        _commands.Add(command);
        return command;
    }

    public Task InitializeAsync() => RunAsync(() => LoadAsync("Today's tasks", service => service.GetTodayTasksAsync(CancellationToken.None)));

    public void OpenAddTaskForDate(DateTime date)
    {
        var now = DateTime.Now;
        OpenAddTask(date.Date.AddHours(now.Hour).AddMinutes(now.Minute));
    }

    public Task LoadTasksForDateAsync(DateTime date) => RunAsync(() =>
        LoadAsync(
            $"Tasks for {date.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)}",
            service => service.GetTasksForDateAsync(date, CancellationToken.None)));

    public Task SetTaskCompletedAsync(PersonalTask task, bool isCompleted) =>
        RunAsync(() => UpdateTaskCompletionAsync(task, isCompleted));

    public Task RescheduleTaskAsync(PersonalTask task, DateTime newStart) =>
        RunAsync(() => RescheduleTaskCoreAsync(task, newStart));

    public Task QueueTaskDeletionAsync(PersonalTask task) => RunAsync(async () =>
    {
        using var scope = _scopeFactory.CreateScope();
        await scope.ServiceProvider
            .GetRequiredService<IPersonalTaskService>()
            .QueueTaskDeletionAsync(task.Id, CancellationToken.None);
        FeedbackIsSuccess = true;
        Feedback = "Task deletion queued.";
    });

    public Task RefreshAfterAdminAsync() => RunAsync(async () =>
    {
        if (_calendarMonth.HasValue)
            await RefreshCalendarMonthAsync(_calendarMonth.Value);
        if (_query is not null)
            await LoadAsync(ListTitle, _query);
        else
            await RefreshSummaryAsync();
    });

    public Task LoadCalendarMonthAsync(DateTime month)
    {
        _calendarMonth = new DateTime(month.Year, month.Month, 1);
        return RunAsync(() => RefreshCalendarMonthAsync(_calendarMonth.Value));
    }

    private async Task RunAsync(Func<Task> action)
    {
        FeedbackIsSuccess = false;
        _busy = true;
        Changed(nameof(IsReady));
        _commands.ForEach(command => command.Notify());
        try { await action(); }
        catch (Exception exception)
        {
            Feedback = exception is SqliteException { SqliteErrorCode: 1 }
                ? "Could not read the database. Check that the existing database migrations have been applied."
                : $"Could not complete this action: {exception.Message}";
            if (Summary == "Loading your tasks…") Summary = "Your task summary is unavailable.";
        }
        finally
        {
            _busy = false;
            Changed(nameof(IsReady));
            _commands.ForEach(command => command.Notify());
        }
    }

    private async Task RefreshSummaryAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPersonalTaskService>();
        var todayTasks = await service.GetTodayTasksAsync(CancellationToken.None);
        var pending = await service.GetTodayPendingTasksCountAsync(CancellationToken.None);
        TodayTasks.Clear();
        foreach (var task in todayTasks) TodayTasks.Add(task);
        var pendingLabel = pending == 1 ? "pending task" : "pending tasks";
        Summary = $"You have {pending} {pendingLabel}.";
    }

    private async Task LoadAsync(string title, Func<IPersonalTaskService, Task<IEnumerable<PersonalTask>>> query)
    {
        var loadVersion = ++_loadVersion;
        Feedback = "";
        ShowEditor = false;
        ShowList = false;
        ListTitle = title;
        Tasks.Clear();
        _query = query;
        using var scope = _scopeFactory.CreateScope();
        var tasks = await query(scope.ServiceProvider.GetRequiredService<IPersonalTaskService>());
        if (loadVersion != _loadVersion)
            return;

        foreach (var task in tasks
                     .OrderBy(task => task.StartTimestamp ?? task.LimitTimestamp ?? task.EndTimestamp ?? DateTime.MaxValue)
                     .ThenBy(task => task.Name))
            Tasks.Add(task);
        await RefreshSummaryAsync();
    }

    private async Task UpdateTaskCompletionAsync(PersonalTask task, bool isCompleted)
    {
        Feedback = "";
        var previousStatus = task.Status;
        var previousClosedTimestamp = task.ClosedTimestamp;
        var previousModifiedTimestamp = task.ModifiedTimestamp;
        var now = DateTime.Now;

        task.Status = isCompleted ? ETaskStatus.Completed : ETaskStatus.Pending;
        task.ClosedTimestamp = isCompleted ? now : null;
        task.ModifiedTimestamp = now;

        using var scope = _scopeFactory.CreateScope();
        var result = await scope.ServiceProvider
            .GetRequiredService<IPersonalTaskService>()
            .UpdatePersonalTaskAsync(task, CancellationToken.None);

        if (!result.IsSuccess)
        {
            task.Status = previousStatus;
            task.ClosedTimestamp = previousClosedTimestamp;
            task.ModifiedTimestamp = previousModifiedTimestamp;
            Feedback = result.Message;
            return;
        }

        await _notificationScheduler.SynchronizeTaskAsync(task.Id);

        if (_calendarMonth.HasValue)
            await RefreshCalendarMonthAsync(_calendarMonth.Value);
        if (_query is not null)
            await LoadAsync(ListTitle, _query);
        else
            await RefreshSummaryAsync();

        FeedbackIsSuccess = true;
        Feedback = isCompleted ? "Task completed." : "Task marked as pending.";
    }

    private async Task RescheduleTaskCoreAsync(PersonalTask task, DateTime newStart)
    {
        Feedback = "";
        var oldStart = task.StartTimestamp;
        var oldEnd = task.EndTimestamp;
        var oldDeadline = task.LimitTimestamp;
        var oldModified = task.ModifiedTimestamp;

        if (oldStart.HasValue)
        {
            var shift = newStart - oldStart.Value;
            if (task.EndTimestamp.HasValue)
                task.EndTimestamp = task.EndTimestamp.Value.Add(shift);
            if (task.LimitTimestamp.HasValue)
                task.LimitTimestamp = task.LimitTimestamp.Value.Add(shift);
        }

        task.StartTimestamp = newStart;
        task.ModifiedTimestamp = DateTime.Now;

        using var scope = _scopeFactory.CreateScope();
        var result = await scope.ServiceProvider
            .GetRequiredService<IPersonalTaskService>()
            .UpdatePersonalTaskAsync(task, CancellationToken.None);

        if (!result.IsSuccess)
        {
            task.StartTimestamp = oldStart;
            task.EndTimestamp = oldEnd;
            task.LimitTimestamp = oldDeadline;
            task.ModifiedTimestamp = oldModified;
            Feedback = result.Message;
            return;
        }

        await _notificationScheduler.SynchronizeTaskAsync(task.Id);
        if (_calendarMonth.HasValue)
            await RefreshCalendarMonthAsync(_calendarMonth.Value);
        if (_query is not null)
            await LoadAsync(ListTitle, _query);
        else
            await RefreshSummaryAsync();

        FeedbackIsSuccess = true;
        Feedback = $"Task rescheduled for {newStart:ddd, MMM d 'at' HH:mm}.";
    }

    private void ScheduleFeedbackDismissal(string feedback)
    {
        _feedbackDismissCancellation?.Cancel();
        _feedbackDismissCancellation?.Dispose();
        _feedbackDismissCancellation = null;

        if (string.IsNullOrWhiteSpace(feedback))
            return;

        var cancellation = new CancellationTokenSource();
        _feedbackDismissCancellation = cancellation;
        _ = DismissFeedbackAsync(feedback, cancellation.Token);
    }

    private async Task DismissFeedbackAsync(string feedback, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
            if (!cancellationToken.IsCancellationRequested && Feedback == feedback)
                Feedback = "";
        }
        catch (OperationCanceledException)
        {
            // A newer notification replaced this one.
        }
    }

    private async Task SaveAsync()
    {
        Feedback = "";
        if (string.IsNullOrWhiteSpace(TaskName)) { Feedback = "Enter a task name."; return; }
        var cron = "";
        var startDateTime = StartDateTime;
        var endDateTime = EndDateTime;
        var deadlineDateTime = IsCurrentTask ? null : DeadlineDateTime;
        if (IsCurrentTask)
        {
            var selectedDays = RecurrenceDays.Where(option => option.IsSelected).Select(option => option.Day).ToArray();
            if (selectedDays.Length == 0) { Feedback = "Select at least one recurrence day."; return; }
            if (!int.TryParse(RecurrenceHour, out var hour) || hour is < 0 or > 23 ||
                !int.TryParse(RecurrenceMinute, out var minute) || minute is < 0 or > 59)
            { Feedback = "Enter a recurrence time between 00:00 and 23:59."; return; }
            cron = CronHelper.GetCronExpression(selectedDays, hour, minute);
            startDateTime = GetNextCurrentTaskStart(selectedDays, hour, minute, startDateTime);
        }
        if (endDateTime.HasValue && endDateTime <= (startDateTime ?? DateTime.Now)) { Feedback = "End must be after start."; return; }
        var now = DateTime.Now;
        var task = new PersonalTask
        {
            Id = Guid.NewGuid(), Name = TaskName.Trim(), Description = Description.Trim(),
            TaskType = TaskType, Topic = Topic, Status = ETaskStatus.Pending,
            SchedluedCron = cron, StartTimestamp = startDateTime, EndTimestamp = endDateTime,
            LimitTimestamp = deadlineDateTime, Notes = Notes.Trim(), CreatedTimestamp = now, ModifiedTimestamp = now
        };
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPersonalTaskService>();
        var result = IsCurrentTask
            ? await service.AddCurrentTaskAsync(task)
            : await service.AddPersonalTaskAsync(task);
        if (!result.IsSuccess)
        {
            Feedback = result.Message;
            if (result.ConflictTasks is not null)
                Feedback += " " + string.Join(", ", result.ConflictTasks.Select(conflict => conflict.Name));
            return;
        }
        await _notificationScheduler.SynchronizeTaskAsync(task.Id);
        ShowEditor = false;
        TaskName = Description = Notes = "";
        TaskType = ETaskType.Casual;
        Topic = ETaskTopic.Other;
        RecurrenceHour = "09";
        RecurrenceMinute = "00";
        StartDateTime = EndDateTime = DeadlineDateTime = null;
        foreach (var day in RecurrenceDays) day.IsSelected = false;
        foreach (var property in new[] { nameof(TaskName), nameof(Description), nameof(Notes) }) Changed(property);
        // The write has succeeded even if refreshing the summary subsequently fails.
        FeedbackIsSuccess = true;
        Feedback = result.Message;
        await RefreshSummaryAsync();
        if (_calendarMonth.HasValue) await RefreshCalendarMonthAsync(_calendarMonth.Value);
        if (_query is not null) await LoadAsync(ListTitle, _query);
        FeedbackIsSuccess = true;
        Feedback = result.Message;
    }

    private static DateTime GetNextCurrentTaskStart(
        IReadOnlyCollection<ECronWeekday> recurrenceDays,
        int hour,
        int minute,
        DateTime? selectedStart)
    {
        var searchFrom = selectedStart?.Date ?? DateTime.Now;
        var candidate = searchFrom.Date.AddHours(hour).AddMinutes(minute);

        for (var offset = 0; offset <= 7; offset++)
        {
            var occurrence = candidate.AddDays(offset);
            if (occurrence >= searchFrom && recurrenceDays.Contains((ECronWeekday)occurrence.DayOfWeek))
                return occurrence;
        }

        // RecurrenceDays is validated before this method is called.
        return candidate;
    }

    private void OpenAddTask(DateTime? startDateTime = null)
    {
        EditorOpenedAt = DateTime.Now;
        TaskName = Description = Notes = "";
        TaskType = ETaskType.Casual;
        Topic = ETaskTopic.Other;
        RecurrenceHour = EditorOpenedAt.Value.Hour.ToString("00", CultureInfo.InvariantCulture);
        RecurrenceMinute = EditorOpenedAt.Value.Minute.ToString("00", CultureInfo.InvariantCulture);
        StartDateTime = startDateTime;
        EndDateTime = DeadlineDateTime = null;
        foreach (var day in RecurrenceDays) day.IsSelected = false;
        foreach (var property in new[] { nameof(TaskName), nameof(Description), nameof(Notes) }) Changed(property);
        Feedback = "";
        ShowList = false;
        ShowEditor = true;
    }

    private async Task RefreshCalendarMonthAsync(DateTime month)
    {
        using var scope = _scopeFactory.CreateScope();
        var tasks = await scope.ServiceProvider
            .GetRequiredService<IPersonalTaskService>()
            .GetMonthTasksAsync(month.Month, CancellationToken.None);

        if (_calendarMonth != month)
            return;

        CalendarTasks.Clear();
        foreach (var task in tasks)
            CalendarTasks.Add(task);
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    { if (EqualityComparer<T>.Default.Equals(field, value)) return false; field = value; Changed(name); return true; }
    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

