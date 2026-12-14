using Microsoft.Extensions.DependencyInjection;
using myspace.application.interfaces;
using myspace.database.entities;
using myspace.shared.RabbitMQ.messages;
using myspace.shared.Statics;

namespace myspace.screen.Services;

public sealed class DeleteTaskBackgroundService(
    IServiceScopeFactory scopeFactory,
    NotificationScheduler notificationScheduler)
    : OutboxBackgroundServiceBase<DeleteTaskMessage>(scopeFactory)
{
    protected override string QueueName => QueuesConfigurations.Names.DeleteTaskQueue;

    public event EventHandler? TasksDeleted;

    protected override async Task HandleAsync(
        AsyncServiceScope scope,
        OutboxMessage message,
        DeleteTaskMessage request,
        CancellationToken cancellationToken)
    {
        var taskService = scope.ServiceProvider.GetRequiredService<IPersonalTaskService>();
        var taskIds = await taskService.GetCurrentTaskFamilyIdsAsync(request.TaskId, cancellationToken);
        if (taskIds.Count == 0)
            return;

        await notificationScheduler.CancelTasksAsync(taskIds, cancellationToken);
        await taskService.DeleteTasksAsync(taskIds, cancellationToken);
        TasksDeleted?.Invoke(this, EventArgs.Empty);
    }
}
