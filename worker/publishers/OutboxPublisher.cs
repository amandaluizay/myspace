using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using myspace.application.extensions;
using myspace.database.entities;
using myspace.database.interfaces;
using myspace.domain.enums;
using myspace.shared.RabbitMQ.interfaces;
using RabbitMQ.Client;

namespace worker.publishers
{
    public sealed class OutboxPublisher(
        IRabbitMqConnectionProvider connectionProvider,
        IServiceScopeFactory scopeFactory,
        ILogger<OutboxPublisher> logger)
        : BackgroundService
    {
        private static readonly TimeSpan EmptyOutboxDelay = TimeSpan.FromSeconds(2);
        private static readonly TimeSpan RecoveryDelay = TimeSpan.FromSeconds(5);
        private const int BatchSize = 50;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var connection = await connectionProvider.GetConnectionAsync(stoppingToken);
                    var channelOptions = new CreateChannelOptions(
                        publisherConfirmationsEnabled: true,
                        publisherConfirmationTrackingEnabled: true);

                    await using var channel = await connection.CreateChannelAsync(
                        channelOptions,
                        stoppingToken);

                    await PublishUntilChannelFailsAsync(channel, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(
                        exception,
                        "Outbox publisher stopped temporarily and will reconnect");

                    await Task.Delay(RecoveryDelay, stoppingToken);
                }
            }
        }

        private async Task PublishUntilChannelFailsAsync(
            IChannel channel,
            CancellationToken stoppingToken)
        {
            var declaredQueues = new HashSet<string>(StringComparer.Ordinal);

            while (!stoppingToken.IsCancellationRequested)
            {
                var publishedCount = await PublishBatchAsync(
                    channel,
                    declaredQueues,
                    stoppingToken);

                if (publishedCount == 0)
                {
                    await Task.Delay(EmptyOutboxDelay, stoppingToken);
                }
            }
        }

        private async Task<int> PublishBatchAsync(
            IChannel channel,
            HashSet<string> declaredQueues,
            CancellationToken cancellationToken)
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var outboxRepository = scope.ServiceProvider.GetRequiredService<IRepository<OutboxMessage>>();
            var now = DateTime.UtcNow;

            var messages = await outboxRepository.Entities
                                                 .AsNoTracking()
                                                 .Where(message =>
                                                       (message.Status == EProcessStatus.New || message.Status == EProcessStatus.Error) &&
                                                       (message.NextAttemptAtUtc == null || message.NextAttemptAtUtc <= now) &&
                                                        message.Attempts < 4)
                                                 .OrderBy(message => message.CreatedTimestamp)
                                                 .Take(BatchSize)
                                                 .ToListAsync(cancellationToken);

            foreach (var message in messages)
            {
                try
                {
                    if (string.IsNullOrEmpty(message.Exchange) &&
                        declaredQueues.Add(message.RoutingKey))
                    {
                        await channel.QueueDeclareAsync(
                            queue: message.RoutingKey,
                            durable: true,
                            exclusive: false,
                            autoDelete: false,
                            cancellationToken: cancellationToken);
                    }

                    var properties = new BasicProperties
                    {
                        ContentType = "application/json",
                        MessageId = message.Id.ToString(),
                        Type = message.Type,
                        Persistent = true
                    };

                    await channel.BasicPublishAsync(
                        exchange: message.Exchange,
                        routingKey: message.RoutingKey,
                        mandatory: true,
                        basicProperties: properties,
                        body: JsonSerializer.SerializeToUtf8Bytes(message),
                        cancellationToken: cancellationToken);

                    var queuedAt = DateTime.UtcNow;
                    await outboxRepository.Entities
                        .Where(current =>
                            current.Id == message.Id &&
                            (current.Status == EProcessStatus.New || current.Status == EProcessStatus.Error))
                        .ExecuteUpdateAsync(
                            setters => setters
                                .SetProperty(current => current.Status, EProcessStatus.Queued)
                                .SetProperty(current => current.ModifiedTimestamp, queuedAt)
                                .SetProperty(current => current.Error, (string?)null)
                                .SetProperty(current => current.NextAttemptAtUtc, (DateTime?)null),
                            cancellationToken);

                    logger.LogInformation(
                        "Outbox message {OutboxMessageId} published to {RoutingKey}",
                        message.Id,
                        message.RoutingKey);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                   message.SetErrorWithRetry(exception);

                   await outboxRepository.UpdateAsync(message);

                    logger.LogWarning(
                        exception,
                        "Could not publish outbox message {OutboxMessageId}; attempt {Attempt}",
                        message.Id,
                        message.Attempts);
                }
            }

            return messages.Count;
        }
    }
}
