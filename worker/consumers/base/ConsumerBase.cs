using Microsoft.EntityFrameworkCore;
using myspace.application.extensions;
using myspace.database.entities;
using myspace.database.interfaces;
using myspace.domain.enums;
using myspace.shared.RabbitMQ.interfaces;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Reflection;
using System.Text.Json;
using worker.attributes;

namespace worker.consumers.@base
{
    public abstract class ConsumerBase: BackgroundService
    {
        private readonly IRabbitMqConnectionProvider _connectionProvider;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger _logger;

        protected ConsumerBase(
            IRabbitMqConnectionProvider connectionProvider,
            IServiceScopeFactory scopeFactory,
            ILogger logger)
        {
            _connectionProvider = connectionProvider;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        private string QueueName
        {
            get
            {
                var attribute = GetType()
                        .GetCustomAttribute<QueueConsumerAttribute>();
                if (attribute is null)
                {
                    throw new InvalidOperationException(
                        $"{GetType().Name} should have " +
                        $"[{nameof(QueueConsumerAttribute)}].");
                }
                return attribute.QueueName;
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var connection = await _connectionProvider.GetConnectionAsync(stoppingToken);

            await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

            await channel.QueueDeclareAsync(
                queue: QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                cancellationToken: stoppingToken);

            await channel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: 1,
                global: false,
                cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += (_, args) =>
                ProcessMessageAsync(
                    channel,
                    args,
                    stoppingToken);

            await channel.BasicConsumeAsync(
                queue: QueueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken);

            _logger.LogInformation(
                "Worker listening {Queue}",
                QueueName);

            try
            {
                await Task.Delay(
                    Timeout.InfiniteTimeSpan,
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogError("Worker being stopped {Queue}", QueueName);
            }
        }

        private async Task ProcessMessageAsync(
            IChannel channel,
            BasicDeliverEventArgs args,
            CancellationToken stoppingToken)
        {
            await using var scope = CreateScope();
            var outboxRepository = scope.ServiceProvider.GetRequiredService<IRepository<OutboxMessage>>();
            OutboxMessage? message = null;
            try
            {
                var jsonMessage = JsonSerializer.Deserialize<OutboxMessage>(args.Body.Span)
                    ?? throw new JsonException(
                       "The message could not be deserialized.");

                message = await outboxRepository.Entities.Where(i => i.Id == jsonMessage.Id).FirstOrDefaultAsync() ??
                    throw new InvalidOperationException($"Message {jsonMessage.Id} not found");

                message.Status = EProcessStatus.Processing;
                message.StartTimestamp = DateTime.Now;
                await outboxRepository.UpdateAsync(message);

                await HandleAsync(message,stoppingToken);

                message.Status = EProcessStatus.Completed;
                message.EndTimestamp = DateTime.Now;
                await outboxRepository.UpdateAsync(message);

                await channel.BasicAckAsync(
                    deliveryTag: args.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);
            }
            catch (Exception exception)
            {
                if (message != null)
                {
                    message.SetErrorWithRetry(exception);
                    await outboxRepository.UpdateAsync(message);
                }

                _logger.LogError(
                    exception,
                    "Error processing message {DeliveryTag} from queue {Queue}; retry was scheduled through the outbox",
                    args.DeliveryTag,
                    QueueName);

                await channel.BasicAckAsync(
                    deliveryTag: args.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);
            }
        }

        protected virtual async Task HandleAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            await Task.CompletedTask;
        }

        protected AsyncServiceScope CreateScope() => _scopeFactory.CreateAsyncScope();
    }
}
