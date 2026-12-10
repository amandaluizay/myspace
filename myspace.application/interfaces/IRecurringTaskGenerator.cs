namespace myspace.application.interfaces;

public interface IRecurringTaskGenerator
{
    Task<RecurringTaskGenerationResult> GenerateAsync(
        Guid parentTaskId,
        CancellationToken cancellationToken = default);
}

public sealed record RecurringTaskGenerationResult(int GeneratedCount, int SkippedCount);
