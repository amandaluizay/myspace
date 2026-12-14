using myspace.application.extensions;
using myspace.application.interfaces;
using myspace.database.entities;
using myspace.shared.RabbitMQ.interfaces;
using myspace.shared.RabbitMQ.messages;
using myspace.shared.Statics;
using worker.attributes;
using worker.consumers.@base;

namespace worker.consumers;

[QueueConsumer(QueuesConfigurations.Names.DeleteTaskQueue)]
public sealed class DeleteTaskWorker(
    IRabbitMqConnectionProvider rabbitMqConnectionProvider,
    IServiceScopeFactory scopeFactory,
    ILogger<DeleteTaskWorker> logger)
    : ConsumerBase(rabbitMqConnectionProvider, scopeFactory, logger)
{
    protected override async Task HandleAsync(
        OutboxMessage message,
        CancellationToken cancellationToken)
    {
        await using var scope = CreateScope();
        var request = message.ExtractMessage<DeleteTaskMessage>()
            ?? throw new InvalidOperationException("The task deletion message is invalid.");
        var taskService = scope.ServiceProvider.GetRequiredService<IPersonalTaskService>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
        var taskIds = await taskService.GetCurrentTaskFamilyIdsAsync(request.TaskId, cancellationToken);
        if (taskIds.Count == 0)
            return;

        await notificationService.CancelForTasksAsync(taskIds, cancellationToken);
        await taskService.DeleteTasksAsync(taskIds, cancellationToken);
    }
}
