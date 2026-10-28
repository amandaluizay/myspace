using myspace.shared.RabbitMQ.interfaces;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Reflection;
using System.Text.Json;
using worker.attributes;

namespace worker.consumers.@base
{
    public abstract class ConsumerBase<TMessage>: BackgroundService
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
            try
            {
                var message = JsonSerializer.Deserialize<TMessage>(args.Body.Span)
                    ?? throw new JsonException(
                       "The message could not be deserialized.");

                await using var scope = _scopeFactory.CreateAsyncScope();

                await HandleAsync(message,stoppingToken);

                await channel.BasicAckAsync(
                    deliveryTag: args.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                // The operation was canceled due to the stopping token being triggered.
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Error processing message {DeliveryTag} from queue {Queue}",
                    args.DeliveryTag,
                    QueueName);

                await channel.BasicNackAsync(
                    deliveryTag: args.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken: stoppingToken);
            }
        }

        protected virtual async Task HandleAsync(TMessage message, CancellationToken cancellationToken)
        {
            await Task.CompletedTask;
        }
    }
}
