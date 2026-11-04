using myspace.shared.RabbitMQ.interfaces;
using myspace.shared.RabbitMQ.messages;
using myspace.shared.Statics;
using worker.attributes;
using worker.consumers.@base;

namespace worker.consumers
{
    [QueueConsumer(QueuesConfigurations.Names.AddCurrentTasksQueue)]
    public sealed class Worker(IRabbitMqConnectionProvider rabbitMqConnectionProvider, IServiceScopeFactory scopeFactory, ILogger<Worker> logger) : ConsumerBase<GenerateCurrentTasksMessage>(rabbitMqConnectionProvider, scopeFactory, logger)
    {
        protected override Task HandleAsync(GenerateCurrentTasksMessage message, CancellationToken cancellationToken)
        {
            logger.LogInformation(
                "Occurrence generation requested for parent task {ParentTaskId}",
                message.ParentTaskId);

            return Task.CompletedTask;
        }
    }
}
