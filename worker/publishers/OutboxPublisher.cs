using System.Text;
using Microsoft.EntityFrameworkCore;
using myspace.database;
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
            var dbContext = scope.ServiceProvider.GetRequiredService<MySpaceDbContext>();
            var now = DateTime.UtcNow;

            var messages = await dbContext.OutboxMessages
                .Where(message =>
                    message.ProcessedAtUtc == null &&
                    (message.NextAttemptAtUtc == null || message.NextAttemptAtUtc <= now))
                .OrderBy(message => message.CreatedAtUtc)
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
                        body: Encoding.UTF8.GetBytes(message.Payload),
                        cancellationToken: cancellationToken);

                    message.ProcessedAtUtc = DateTime.UtcNow;
                    message.LastError = null;
                    message.NextAttemptAtUtc = null;

                    await dbContext.SaveChangesAsync(cancellationToken);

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
                    message.ProcessedAtUtc = null;
                    message.Attempts++;
                    message.LastError = exception.Message.Length <= 4000
                        ? exception.Message
                        : exception.Message[..4000];
                    message.NextAttemptAtUtc = DateTime.UtcNow.Add(GetRetryDelay(message.Attempts));

                    await dbContext.SaveChangesAsync(cancellationToken);

                    logger.LogWarning(
                        exception,
                        "Could not publish outbox message {OutboxMessageId}; attempt {Attempt}",
                        message.Id,
                        message.Attempts);

                    throw;
                }
            }

            return messages.Count;
        }

        private static TimeSpan GetRetryDelay(int attempts)
        {
            var seconds = Math.Min(300, Math.Pow(2, Math.Min(attempts, 8)));
            return TimeSpan.FromSeconds(seconds);
        }
    }
}
