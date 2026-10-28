using myspace.shared.RabbitMQ.interfaces;
using worker.attributes;
using worker.consumers.@base;

namespace worker.consumers
{
    [QueueConsumer("myspace.test")]
    public sealed class Worker(IRabbitMqConnectionProvider rabbitMqConnectionProvider, IServiceScopeFactory scopeFactory, ILogger<Worker> logger) : ConsumerBase<YourMessageType>(rabbitMqConnectionProvider, scopeFactory, logger)
    {
        protected override Task HandleAsync(YourMessageType message, CancellationToken cancellationToken)
        {
            logger.LogInformation(
                "Message received: {Property1}",
                message.Property1);

            return Task.CompletedTask;
        }
    }
}
