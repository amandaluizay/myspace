using Microsoft.Extensions.DependencyInjection;
using myspace.application.interfaces;
using myspace.application.services;
using myspace.database.entities;
using myspace.domain.enums;

namespace myspace.screen.Services;

public sealed class NotificationScheduler(
    IServiceScopeFactory scopeFactory,
    IWindowsNotificationService windowsNotificationService) : IAsyncDisposable
{
    private static readonly TimeSpan ReconciliationInterval = TimeSpan.FromHours(1);
    private static readonly TimeSpan DeliveryGracePeriod = TimeSpan.FromMinutes(5);
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly IWindowsNotificationService _windowsNotificationService = windowsNotificationService;
    private readonly SemaphoreSlim _synchronizationLock = new(1, 1);
    private CancellationTokenSource? _stoppingTokenSource;
    private Task? _runner;

    public void Start()
    {
        if (_runner is not null)
        {
            return;
        }

        _stoppingTokenSource = new CancellationTokenSource();
        _runner = Task.Run(() => RunAsync(_stoppingTokenSource.Token));
    }

    public Task SynchronizeTaskAsync(
        Guid personalTaskId,
        CancellationToken cancellationToken = default) =>
        SynchronizeAsync(personalTaskId, cancellationToken);

    public Task SynchronizeAllAsync(CancellationToken cancellationToken = default) =>
        SynchronizeAsync(null, cancellationToken);

    public async Task CancelTasksAsync(
        IEnumerable<Guid> personalTaskIds,
        CancellationToken cancellationToken = default)
    {
        await _synchronizationLock.WaitAsync(cancellationToken);
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
            var notificationIds = await notificationService.CancelForTasksAsync(
                personalTaskIds,
                cancellationToken);

            foreach (var notificationId in notificationIds)
            {
                try
                {
                    await _windowsNotificationService.CancelNotification(notificationId.ToString(), "myspace-tasks");
                }
                catch (Exception exception) when (
                    exception is not OperationCanceledException ||
                    !cancellationToken.IsCancellationRequested)
                {
                    // The database notification is already canceled. A stale or missing
                    // Windows toast must not prevent the related tasks from being deleted.
                }
            }
        }
        finally
        {
            _synchronizationLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_stoppingTokenSource is null)
        {
            _synchronizationLock.Dispose();
            return;
        }

        await _stoppingTokenSource.CancelAsync();
        if (_runner is not null)
        {
            try
            {
                await _runner;
            }
            catch (OperationCanceledException)
            {
            }
        }

        _stoppingTokenSource.Dispose();
        _synchronizationLock.Dispose();
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        await SynchronizeAsync(null, cancellationToken);

        using var timer = new PeriodicTimer(ReconciliationInterval);
        while (await timer.WaitForNextTickAsync(cancellationToken))
        {
            await SynchronizeAsync(null, cancellationToken);
        }
    }

    private async Task SynchronizeAsync(
        Guid? personalTaskId,
        CancellationToken cancellationToken)
    {
        await _synchronizationLock.WaitAsync(cancellationToken);
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
            if (!personalTaskId.HasValue)
            {
                await notificationService.EnsurePendingTasksAsync(cancellationToken);
            }

            var notifications = await notificationService.GetForSynchronizationAsync(
                personalTaskId,
                cancellationToken);

            foreach (var notification in notifications)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await SynchronizeNotificationAsync(notification, notificationService, cancellationToken);
            }
        }
        finally
        {
            _synchronizationLock.Release();
        }
    }

    private async Task SynchronizeNotificationAsync(
        Notification notification,
        INotificationService notificationService,
        CancellationToken cancellationToken)
    {
        try
        {
            if (notification.Status == ENotificationStatus.Canceled ||
                notification.PersonalTask.Status != ETaskStatus.Pending)
            {
                await _windowsNotificationService.CancelNotification(notification.Id.ToString(), "myspace-tasks");
                if (notification.Status != ENotificationStatus.Canceled)
                {
                    await notificationService.SetStatusAsync(
                        notification.Id,
                        ENotificationStatus.Canceled,
                        cancellationToken: cancellationToken);
                }

                return;
            }

            var now = DateTimeOffset.Now;
            var scheduledAt = ToLocalDateTimeOffset(notification.ScheduledTimestamp);
            if (scheduledAt > now)
            {
                _windowsNotificationService.ScheduleNotification(
                    notification.PersonalTask.Name,
                    GetMessage(notification),
                    scheduledAt,
                    notification.Id.ToString(),
                    "myspace-tasks");

                await notificationService.SetStatusAsync(
                    notification.Id,
                    ENotificationStatus.Scheduled,
                    cancellationToken: cancellationToken);
                return;
            }

            var taskStartsAt = notification.PersonalTask.StartTimestamp;
            if (taskStartsAt.HasValue && DateTime.Now <= taskStartsAt.Value.Add(DeliveryGracePeriod))
            {
                _windowsNotificationService.SendNotification(
                    notification.PersonalTask.Name,
                    GetMessage(notification),
                    notification.Id.ToString(),
                    "myspace-tasks");

                await notificationService.SetStatusAsync(
                    notification.Id,
                    ENotificationStatus.Sent,
                    cancellationToken: cancellationToken);
                return;
            }

            await _windowsNotificationService.CancelNotification(notification.Id.ToString(), "myspace-tasks");
            await notificationService.SetStatusAsync(
                notification.Id,
                ENotificationStatus.Canceled,
                cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await notificationService.SetStatusAsync(
                notification.Id,
                ENotificationStatus.Failed,
                exception.Message,
                cancellationToken);
        }
    }

    private static string GetMessage(Notification notification) =>
        string.IsNullOrWhiteSpace(notification.PersonalTask.Description)
            ? $"Your task starts at {notification.PersonalTask.StartTimestamp:t}."
            : notification.PersonalTask.Description;

    private static DateTimeOffset ToLocalDateTimeOffset(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => new DateTimeOffset(value).ToLocalTime(),
            DateTimeKind.Local => new DateTimeOffset(value),
            _ => new DateTimeOffset(value, TimeZoneInfo.Local.GetUtcOffset(value))
        };
}
