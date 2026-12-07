using myspace.database.entities;
using myspace.domain.enums;

namespace myspace.application.interfaces;

public interface INotificationService
{
    Task EnsureForTaskAsync(PersonalTask task, CancellationToken cancellationToken = default);

    Task EnsurePendingTasksAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Notification>> GetForSynchronizationAsync(
        Guid? personalTaskId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> CancelForTasksAsync(
        IEnumerable<Guid> personalTaskIds,
        CancellationToken cancellationToken = default);

    Task SetStatusAsync(
        Guid notificationId,
        ENotificationStatus status,
        string? error = null,
        CancellationToken cancellationToken = default);
}
