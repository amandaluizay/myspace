using myspace.shared.RabbitMQ.interfaces;

namespace worker
{
    public sealed class Worker(IRabbitMqConnectionProvider rabbitMqConnectionProvider, IServiceScopeFactory scopeFactory, ILogger<Worker> logger) : WorkerBase<YourMessageType>(rabbitMqConnectionProvider, scopeFactory, logger)
    {
        protected override Task HandleAsync(YourMessageType message, CancellationToken cancellationToken)
        {
            logger.LogInformation(message.Property1);
            return Task.CompletedTask;
        }
    }
}