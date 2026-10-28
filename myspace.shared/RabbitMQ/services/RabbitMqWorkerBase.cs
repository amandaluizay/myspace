using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using myspace.shared.RabbitMQ.interfaces;
using RabbitMQ.Client;

namespace myspace.shared.RabbitMQ.services
{
    public abstract class RabbitMqWorkerBase<TMessage>
            : BackgroundService
    {
        private readonly IRabbitMqConnectionProvider _connectionProvider;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger _logger;
        privat

        protected RabbitMqWorkerBase(
            IRabbitMqConnectionProvider connectionProvider,
            IServiceScopeFactory scopeFactory,
            ILogger logger)
        {
            _connectionProvider = connectionProvider;
            _scopeFactory = scopeFactory;
            _logger = logger;

            _settings = GetType()
                .GetCustomAttribute<RabbitWorkerAttribute>()
                ?? throw new InvalidOperationException(
                    $"{GetType().Name} precisa possuir " +
                    $"[{nameof(RabbitWorkerAttribute)}].");
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            var connection =
                await _connectionProvider.GetConnectionAsync(
                    stoppingToken);

            // Um channel durante toda a vida deste Worker.
            await using var channel =
                await connection.CreateChannelAsync(
                    cancellationToken: stoppingToken);

            await channel.QueueDeclareAsync(
                queue: _settings.QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                cancellationToken: stoppingToken);

            await channel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: _settings.PrefetchCount,
                global: false,
                cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += (_, args) =>
                ProcessMessageAsync(
                    channel,
                    args,
                    stoppingToken);

            await channel.BasicConsumeAsync(
                queue: _settings.QueueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken);

            _logger.LogInformation(
                "Worker {Worker} escutando a fila {Queue}",
                GetType().Name,
                _settings.QueueName);

            try
            {
                await Task.Delay(
                    Timeout.InfiniteTimeSpan,
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation(
                    "Worker {Worker} sendo encerrado",
                    GetType().Name);
            }
        }

        private async Task ProcessMessageAsync(
            IChannel channel,
            BasicDeliverEventArgs args,
            CancellationToken stoppingToken)
        {
            try
            {
                var message =
                    JsonSerializer.Deserialize<TMessage>(
                        args.Body.Span)
                    ?? throw new JsonException(
                        "A mensagem resultou em um objeto nulo.");

                // Um scope novo para esta mensagem.
                await using var scope =
                    _scopeFactory.CreateAsyncScope();

                var handler = scope.ServiceProvider
                    .GetRequiredService<
                        IRabbitMessageHandler<TMessage>>();

                await handler.HandleAsync(
                    message,
                    stoppingToken);

                await channel.BasicAckAsync(
                    deliveryTag: args.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                // A mensagem continuará sem ACK.
                // Ao fechar o channel, o RabbitMQ poderá entregá-la novamente.
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Erro processando mensagem {DeliveryTag} da fila {Queue}",
                    args.DeliveryTag,
                    _settings.QueueName);

                await channel.BasicNackAsync(
                    deliveryTag: args.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken: stoppingToken);
            }
        }
    }
}
}

}
