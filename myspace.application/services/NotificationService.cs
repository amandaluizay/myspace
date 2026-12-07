using Microsoft.EntityFrameworkCore;
using myspace.application.interfaces;
using myspace.database.entities;
using myspace.database.interfaces;
using myspace.domain.enums;

namespace myspace.application.services;

public sealed class NotificationService(
    IRepository<Notification> notificationRepository,
    IRepository<PersonalTask> personalTaskRepository)
    : INotificationService
{
    private static readonly TimeSpan ReminderOffset = TimeSpan.FromMinutes(5);
    private readonly IRepository<Notification> _notificationRepository = notificationRepository;
    private readonly IRepository<PersonalTask> _personalTaskRepository = personalTaskRepository;

    public async Task EnsureForTaskAsync(
        PersonalTask task,
        CancellationToken cancellationToken = default)
    {
        var notification = await _notificationRepository.Entities
            .AsNoTracking()
            .FirstOrDefaultAsync(
                current => current.PersonalTaskId == task.Id,
                cancellationToken);

        var shouldNotify = task.Status == ETaskStatus.Pending && task.StartTimestamp.HasValue;
        if (notification is null && !shouldNotify)
        {
            return;
        }

        var now = DateTime.UtcNow;
        if (notification is null)
        {
            notification = new Notification
            {
                Id = Guid.NewGuid(),
                PersonalTaskId = task.Id,
                Name = $"Reminder for {task.Name}",
                Description = task.Description,
                ScheduledTimestamp = task.StartTimestamp!.Value.Subtract(ReminderOffset),
                Status = ENotificationStatus.Pending,
                CreatedTimestamp = now,
                ModifiedTimestamp = now
            };

            await _notificationRepository.AddAsync(notification);
            return;
        }

        if (!shouldNotify)
        {
            if (notification.Status != ENotificationStatus.Canceled)
            {
                notification.Status = ENotificationStatus.Canceled;
                notification.ModifiedTimestamp = now;
                notification.Error = null;
                await _notificationRepository.UpdateAsync(notification);
            }

            return;
        }

        var scheduledTimestamp = task.StartTimestamp!.Value.Subtract(ReminderOffset);
        var scheduleChanged = notification.ScheduledTimestamp != scheduledTimestamp;
        var contentChanged = notification.Name != $"Reminder for {task.Name}" ||
                             notification.Description != task.Description;

        if (!scheduleChanged && notification.Status == ENotificationStatus.Sent)
        {
            return;
        }

        if (!scheduleChanged && !contentChanged &&
            notification.Status is ENotificationStatus.Pending or ENotificationStatus.Scheduled)
        {
            return;
        }

        notification.Name = $"Reminder for {task.Name}";
        notification.Description = task.Description;
        notification.ScheduledTimestamp = scheduledTimestamp;
        notification.Status = ENotificationStatus.Pending;
        notification.SentTimestamp = null;
        notification.Attempts = 0;
        notification.Error = null;
        notification.ModifiedTimestamp = now;
        await _notificationRepository.UpdateAsync(notification);
    }

    public async Task EnsurePendingTasksAsync(CancellationToken cancellationToken = default)
    {
        var tasks = await _personalTaskRepository.Entities
            .AsNoTracking()
            .Where(task => task.Status == ETaskStatus.Pending && task.StartTimestamp.HasValue)
            .ToListAsync(cancellationToken);

        foreach (var task in tasks)
        {
            await EnsureForTaskAsync(task, cancellationToken);
        }
    }

    public async Task<IReadOnlyList<Notification>> GetForSynchronizationAsync(
        Guid? personalTaskId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _notificationRepository.Entities
            .AsNoTracking()
            .Include(notification => notification.PersonalTask)
            .Where(notification =>
                notification.Status == ENotificationStatus.Pending ||
                notification.Status == ENotificationStatus.Scheduled ||
                notification.Status == ENotificationStatus.Failed ||
                notification.Status == ENotificationStatus.Canceled);

        if (personalTaskId.HasValue)
        {
            query = query.Where(notification => notification.PersonalTaskId == personalTaskId.Value);
        }

        return await query
            .OrderBy(notification => notification.ScheduledTimestamp)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> CancelForTasksAsync(
        IEnumerable<Guid> personalTaskIds,
        CancellationToken cancellationToken = default)
    {
        var taskIds = personalTaskIds.Distinct().ToArray();
        if (taskIds.Length == 0)
        {
            return [];
        }

        var notifications = await _notificationRepository.Entities
            .AsNoTracking()
            .Where(notification => taskIds.Contains(notification.PersonalTaskId))
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        foreach (var notification in notifications.Where(notification =>
                     notification.Status is not ENotificationStatus.Sent and not ENotificationStatus.Canceled))
        {
            notification.Status = ENotificationStatus.Canceled;
            notification.ModifiedTimestamp = now;
            notification.Error = null;
            await _notificationRepository.UpdateAsync(notification);
        }

        return notifications.Select(notification => notification.Id).ToArray();
    }

    public async Task SetStatusAsync(
        Guid notificationId,
        ENotificationStatus status,
        string? error = null,
        CancellationToken cancellationToken = default)
    {
        var notification = await _notificationRepository.Entities
            .AsNoTracking()
            .FirstOrDefaultAsync(current => current.Id == notificationId, cancellationToken)
            ?? throw new InvalidOperationException($"Notification {notificationId} was not found.");

        notification.Status = status;
        notification.ModifiedTimestamp = DateTime.UtcNow;
        notification.Error = error is { Length: > 4000 } ? error[..4000] : error;

        if (status == ENotificationStatus.Sent)
        {
            notification.SentTimestamp = DateTime.UtcNow;
        }

        if (status == ENotificationStatus.Failed)
        {
            notification.Attempts++;
        }

        await _notificationRepository.UpdateAsync(notification);
    }
}
