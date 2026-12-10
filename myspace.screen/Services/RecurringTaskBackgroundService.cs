using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using myspace.application.extensions;
using myspace.application.interfaces;
using myspace.database.entities;
using myspace.database.interfaces;
using myspace.domain.enums;
using myspace.shared.RabbitMQ.messages;

namespace myspace.screen.Services;

public sealed class RecurringTaskBackgroundService(
    IServiceScopeFactory scopeFactory,
    NotificationScheduler notificationScheduler) : IAsyncDisposable
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(10);
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly NotificationScheduler _notificationScheduler = notificationScheduler;
    private CancellationTokenSource? _stoppingTokenSource;
    private Task? _runner;

    public void Start()
    {
        if (_runner is not null)
            return;

        _stoppingTokenSource = new CancellationTokenSource();
        _runner = Task.Run(() => RunAsync(_stoppingTokenSource.Token));
    }

    public async ValueTask DisposeAsync()
    {
        if (_stoppingTokenSource is null)
            return;

        await _stoppingTokenSource.CancelAsync();
        if (_runner is not null)
        {
            try { await _runner; }
            catch (OperationCanceledException) { }
        }

        _stoppingTokenSource.Dispose();
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        await ProcessPendingMessagesAsync(cancellationToken);
        using var timer = new PeriodicTimer(PollingInterval);
        while (await timer.WaitForNextTickAsync(cancellationToken))
            await ProcessPendingMessagesAsync(cancellationToken);
    }

    private async Task ProcessPendingMessagesAsync(CancellationToken cancellationToken)
    {
        var processedAny = false;
        using var scope = _scopeFactory.CreateScope();
        var outboxRepository = scope.ServiceProvider.GetRequiredService<IRepository<OutboxMessage>>();
        var generator = scope.ServiceProvider.GetRequiredService<IRecurringTaskGenerator>();
        var retryBefore = DateTime.UtcNow;
        var staleProcessingBefore = DateTime.UtcNow.AddMinutes(-5);

        var messages = await outboxRepository.Entities
            .AsNoTracking()
            .Where(message =>
                message.Type == nameof(GenerateCurrentTasksMessage) &&
                (message.Status == EProcessStatus.New ||
                 message.Status == EProcessStatus.Queued ||
                 (message.Status == EProcessStatus.Error &&
                  (!message.NextAttemptAtUtc.HasValue || message.NextAttemptAtUtc <= retryBefore)) ||
                 (message.Status == EProcessStatus.Processing &&
                  message.ModifiedTimestamp <= staleProcessingBefore)))
            .OrderBy(message => message.CreatedTimestamp)
            .Take(20)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                message.Status = EProcessStatus.Processing;
                message.StartTimestamp = DateTime.Now;
                message.ModifiedTimestamp = DateTime.UtcNow;
                await outboxRepository.UpdateAsync(message);

                var request = message.ExtractMessage<GenerateCurrentTasksMessage>()
                    ?? throw new InvalidOperationException("The recurring task message is invalid.");
                await generator.GenerateAsync(request.ParentTaskId, cancellationToken);

                message.Status = EProcessStatus.Completed;
                message.EndTimestamp = DateTime.Now;
                message.Error = null;
                message.ModifiedTimestamp = DateTime.UtcNow;
                await outboxRepository.UpdateAsync(message);
                processedAny = true;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                message.SetErrorWithRetry(exception);
                await outboxRepository.UpdateAsync(message);
            }
        }

        if (processedAny)
            await _notificationScheduler.SynchronizeAllAsync(cancellationToken);
    }
}
