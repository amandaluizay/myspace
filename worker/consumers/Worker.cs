using myspace.application.extensions;
using myspace.application.interfaces;
using myspace.database.entities;
using myspace.shared.RabbitMQ.interfaces;
using myspace.shared.RabbitMQ.messages;
using myspace.shared.Statics;
using worker.attributes;
using worker.consumers.@base;

namespace worker.consumers;

[QueueConsumer(QueuesConfigurations.Names.AddCurrentTasksQueue)]
public sealed class Worker(
    IRabbitMqConnectionProvider rabbitMqConnectionProvider,
    IServiceScopeFactory scopeFactory,
    ILogger<Worker> logger)
    : ConsumerBase(rabbitMqConnectionProvider, scopeFactory, logger)
{
    protected override async Task HandleAsync(
        OutboxMessage message,
        CancellationToken cancellationToken)
    {
        await using var scope = CreateScope();
        var generator = scope.ServiceProvider.GetRequiredService<IRecurringTaskGenerator>();
        var request = message.ExtractMessage<GenerateCurrentTasksMessage>();

        if (request is null)
        {
            logger.LogWarning(
                "Message {MessageId} is not a valid recurring task request",
                message.Id);
            return;
        }

        var result = await generator.GenerateAsync(request.ParentTaskId, cancellationToken);
        logger.LogInformation(
            "Generated {GeneratedCount} occurrences and skipped {SkippedCount} for parent task {ParentTaskId}",
            result.GeneratedCount,
            result.SkippedCount,
            request.ParentTaskId);
    }
}
