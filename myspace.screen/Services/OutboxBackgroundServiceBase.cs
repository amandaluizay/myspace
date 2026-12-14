using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using myspace.application.extensions;
using myspace.database.entities;
using myspace.database.interfaces;
using myspace.domain.enums;

namespace myspace.screen.Services;

public abstract class OutboxBackgroundServiceBase<TMessage>(IServiceScopeFactory scopeFactory) : IAsyncDisposable
    where TMessage : class
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(10);
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private CancellationTokenSource? _stoppingTokenSource;
    private Task? _runner;

    protected abstract string QueueName { get; }

    public void Start()
    {
        if (_runner is not null)
            return;

        _stoppingTokenSource = new CancellationTokenSource();
        _runner = Task.Run(() => ExecuteAsync(_stoppingTokenSource.Token));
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

    protected abstract Task HandleAsync(
        AsyncServiceScope scope,
        OutboxMessage message,
        TMessage request,
        CancellationToken cancellationToken);

    private async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        await ProcessPendingMessagesAsync(cancellationToken);
        using var timer = new PeriodicTimer(PollingInterval);
        while (await timer.WaitForNextTickAsync(cancellationToken))
            await ProcessPendingMessagesAsync(cancellationToken);
    }

    private async Task ProcessPendingMessagesAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var outboxRepository = scope.ServiceProvider.GetRequiredService<IRepository<OutboxMessage>>();
        var retryBefore = DateTime.UtcNow;
        var staleProcessingBefore = retryBefore.AddMinutes(-5);

        var messages = await outboxRepository.Entities
            .AsNoTracking()
            .Where(message =>
                message.RoutingKey == QueueName &&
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

                var request = message.ExtractMessage<TMessage>()
                    ?? throw new InvalidOperationException($"The {typeof(TMessage).Name} message is invalid.");
                await HandleAsync(scope, message, request, cancellationToken);

                message.Status = EProcessStatus.Completed;
                message.EndTimestamp = DateTime.Now;
                message.Error = null;
                message.ModifiedTimestamp = DateTime.UtcNow;
                await outboxRepository.UpdateAsync(message);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                message.SetErrorWithRetry(exception);
                await outboxRepository.UpdateAsync(message);
            }
        }
    }
}
