using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using myspace.application.interfaces;
using myspace.database.entities;
using myspace.domain.enums;

namespace myspace.screen.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly List<AsyncCommand> _commands = [];
    private string _summary = "Loading your tasks…";
    private string _feedback = "";
    private string _listTitle = "";
    private bool _busy;
    private bool _showList;
    private bool _showEditor;
    private Func<IPersonalTaskService, Task<IEnumerable<PersonalTask>>>? _query;

    public MainViewModel(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
        TodayCommand = Command(() => LoadAsync("Today's tasks", service => service.GetTodayTasksAsync(CancellationToken.None)));
        PendingCommand = Command(() => LoadAsync("Today's pending tasks", service => service.GetTodayPendingTasksAsync(CancellationToken.None)));
        WindowCommand = Command(() => LoadAsync(SelectedWindow == EWindowPeriod.ThisWeek ? "This week" : "Last week", service => service.GetWindowTasksAsync(SelectedWindow, CancellationToken.None)));
        NextCommand = Command(() => LoadAsync($"Next {(int)SelectedNextPeriod} days", service => service.GetNextPeriodTasksAsync(SelectedNextPeriod, CancellationToken.None)));
        AddCommand = Command(() => { ShowEditor = true; ShowList = false; Feedback = ""; return Task.CompletedTask; });
        CancelCommand = Command(() => { ShowEditor = false; Feedback = ""; return Task.CompletedTask; });
        SaveCommand = Command(SaveAsync);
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
        }
    }
    public bool HasFeedback => !string.IsNullOrWhiteSpace(Feedback);
    public string ListTitle { get => _listTitle; private set => Set(ref _listTitle, value); }
    public bool ShowList { get => _showList; private set => Set(ref _showList, value); }
    public bool ShowEditor { get => _showEditor; private set => Set(ref _showEditor, value); }
    public bool IsReady => !_busy;
    public ObservableCollection<PersonalTask> Tasks { get; } = [];
    public ObservableCollection<PersonalTask> TodayTasks { get; } = [];
    public EWindowPeriod[] WindowPeriods { get; } = [EWindowPeriod.ThisWeek, EWindowPeriod.LastWeek];
    public ENextPeriod[] NextPeriods { get; } = Enum.GetValues<ENextPeriod>();
    public ETaskType[] TaskTypes { get; } = Enum.GetValues<ETaskType>();
    public ETaskTopic[] Topics { get; } = Enum.GetValues<ETaskTopic>();
    public EWindowPeriod SelectedWindow { get; set; } = EWindowPeriod.ThisWeek;
    public ENextPeriod SelectedNextPeriod { get; set; } = ENextPeriod.Week;
    public string TaskName { get; set; } = "";
    public string Description { get; set; } = "";
    public ETaskType TaskType { get; set; } = ETaskType.Casual;
    public ETaskTopic Topic { get; set; } = ETaskTopic.Other;
    public string Cron { get; set; } = "";
    public string Start { get; set; } = "";
    public string End { get; set; } = "";
    public string Deadline { get; set; } = "";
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

    public Task InitializeAsync() => RunAsync(RefreshSummaryAsync);

    private async Task RunAsync(Func<Task> action)
    {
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
        var today = TodayTasks.Count;
        Summary = $"You have {today} task{(today == 1 ? "" : "s")} today and {pending} pending.";
    }

    private async Task LoadAsync(string title, Func<IPersonalTaskService, Task<IEnumerable<PersonalTask>>> query)
    {
        Feedback = "";
        ShowEditor = false;
        ShowList = true;
        ListTitle = title;
        Tasks.Clear();
        _query = query;
        using var scope = _scopeFactory.CreateScope();
        var tasks = await query(scope.ServiceProvider.GetRequiredService<IPersonalTaskService>());
        foreach (var task in tasks) Tasks.Add(task);
        Feedback = Tasks.Count == 0 ? "No tasks for this period." : "";
        await RefreshSummaryAsync();
    }

    private async Task SaveAsync()
    {
        Feedback = "";
        if (string.IsNullOrWhiteSpace(TaskName)) { Feedback = "Enter a task name."; return; }
        if (TaskType == ETaskType.Current && string.IsNullOrWhiteSpace(Cron)) { Feedback = "Recurring tasks require a cron expression."; return; }
        if (!TryDate(Start, out var start) || !TryDate(End, out var end) || !TryDate(Deadline, out var deadline))
        { Feedback = "Use yyyy-MM-dd HH:mm for dates, or leave optional dates empty."; return; }
        if (end.HasValue && end <= (start ?? DateTime.Now)) { Feedback = "End must be after start."; return; }
        var now = DateTime.UtcNow;
        var task = new PersonalTask
        {
            Id = Guid.NewGuid(), Name = TaskName.Trim(), Description = Description.Trim(),
            TaskType = TaskType, Topic = Topic, Status = ETaskStatus.Pending,
            SchedluedCron = Cron.Trim(), StartTimestamp = start, EndTimestamp = end,
            LimitTimestamp = deadline, Notes = Notes.Trim(), CreatedTimestamp = now, ModifiedTimestamp = now
        };
        using var scope = _scopeFactory.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IPersonalTaskService>().AddPersonalTaskAsync(task);
        if (!result.IsSuccess)
        {
            Feedback = result.Message;
            if (result.ConflictTasks is not null)
                Feedback += " " + string.Join(", ", result.ConflictTasks.Select(conflict => conflict.Name));
            return;
        }
        ShowEditor = false;
        TaskName = Description = Cron = Start = End = Deadline = Notes = "";
        foreach (var property in new[] { nameof(TaskName), nameof(Description), nameof(Cron), nameof(Start), nameof(End), nameof(Deadline), nameof(Notes) }) Changed(property);
        // The write has succeeded even if refreshing the summary subsequently fails.
        Feedback = result.Message;
        await RefreshSummaryAsync();
        if (_query is not null) await LoadAsync(ListTitle, _query);
        Feedback = result.Message;
    }

    private static bool TryDate(string text, out DateTime? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        if (!DateTime.TryParseExact(text.Trim(), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)) return false;
        value = parsed;
        return true;
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    { if (EqualityComparer<T>.Default.Equals(field, value)) return; field = value; Changed(name); }
    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

