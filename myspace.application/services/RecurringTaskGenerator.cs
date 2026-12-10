using Cronos;
using myspace.application.helpers;
using myspace.application.interfaces;
using myspace.database.entities;
using myspace.domain.enums;

namespace myspace.application.services;

public sealed class RecurringTaskGenerator(IPersonalTaskService taskService) : IRecurringTaskGenerator
{
    private const int GenerationWindowInDays = 180;
    private readonly IPersonalTaskService _taskService = taskService;

    public async Task<RecurringTaskGenerationResult> GenerateAsync(
        Guid parentTaskId,
        CancellationToken cancellationToken = default)
    {
        var parentTask = await _taskService.GetTaskByIdAsync(parentTaskId);
        if (parentTask is null ||
            parentTask.TaskType != ETaskType.Current ||
            string.IsNullOrWhiteSpace(parentTask.SchedluedCron))
            return new RecurringTaskGenerationResult(0, 0);

        var firstOccurrence = parentTask.StartTimestamp ?? parentTask.CreatedTimestamp;
        var generationLimit = firstOccurrence.AddDays(GenerationWindowInDays);
        var limitYear = firstOccurrence.Year;
        var previousOccurrence = firstOccurrence;
        var timeZone = TimeZoneInfo.Local;
        var now = DateTime.Now;
        var generatedCount = 0;
        var skippedCount = 0;

        try
        {
            while (CronHelper.GetNextRun(parentTask.SchedluedCron, previousOccurrence, timeZone) is { } nextOccurrence &&
                   nextOccurrence <= generationLimit &&
                   nextOccurrence.Year == limitYear)
            {
                previousOccurrence = nextOccurrence;
                cancellationToken.ThrowIfCancellationRequested();

                var result = await _taskService.AddPersonalTaskAsync(
                    CreateOccurrence(parentTask, nextOccurrence, now));
                if (result.IsSuccess)
                    generatedCount++;
                else
                    skippedCount++;
            }
        }
        catch (CronFormatException)
        {
            return new RecurringTaskGenerationResult(0, 0);
        }

        return new RecurringTaskGenerationResult(generatedCount, skippedCount);
    }

    private static PersonalTask CreateOccurrence(
        PersonalTask parentTask,
        DateTime startTimestamp,
        DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        Name = parentTask.Name,
        Description = parentTask.Description,
        TaskType = parentTask.TaskType,
        Status = ETaskStatus.Pending,
        Topic = parentTask.Topic,
        SchedluedCron = parentTask.SchedluedCron,
        StartTimestamp = startTimestamp,
        EndTimestamp = GetOccurrenceEnd(parentTask, startTimestamp),
        Notes = parentTask.Notes,
        ParentTaskId = parentTask.Id,
        CreatedTimestamp = now,
        ModifiedTimestamp = now
    };

    private static DateTime? GetOccurrenceEnd(PersonalTask parentTask, DateTime occurrenceStart)
    {
        if (parentTask.StartTimestamp is not { } parentStart ||
            parentTask.EndTimestamp is not { } parentEnd)
            return null;

        return occurrenceStart.Add(parentEnd - parentStart);
    }
}
