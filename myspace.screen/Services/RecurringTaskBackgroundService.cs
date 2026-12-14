using Microsoft.Extensions.DependencyInjection;
using myspace.application.interfaces;
using myspace.database.entities;
using myspace.shared.RabbitMQ.messages;
using myspace.shared.Statics;

namespace myspace.screen.Services;

public sealed class RecurringTaskBackgroundService(
    IServiceScopeFactory scopeFactory,
    NotificationScheduler notificationScheduler)
    : OutboxBackgroundServiceBase<GenerateCurrentTasksMessage>(scopeFactory)
{
    protected override string QueueName => QueuesConfigurations.Names.AddCurrentTasksQueue;

    protected override async Task HandleAsync(
        AsyncServiceScope scope,
        OutboxMessage message,
        GenerateCurrentTasksMessage request,
        CancellationToken cancellationToken)
    {
        var generator = scope.ServiceProvider.GetRequiredService<IRecurringTaskGenerator>();
        await generator.GenerateAsync(request.ParentTaskId, cancellationToken);
        await notificationScheduler.SynchronizeAllAsync(cancellationToken);
    }
}
