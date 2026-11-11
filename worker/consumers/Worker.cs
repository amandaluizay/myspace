using Cronos;
using myspace.application.extensions;
using myspace.application.helpers;
using myspace.application.interfaces;
using myspace.database.entities;
using myspace.domain.enums;
using myspace.shared.RabbitMQ.interfaces;
using myspace.shared.RabbitMQ.messages;
using myspace.shared.Statics;
using worker.attributes;
using worker.consumers.@base;

namespace worker.consumers
{
    [QueueConsumer(QueuesConfigurations.Names.AddCurrentTasksQueue)]
    public sealed class Worker(IRabbitMqConnectionProvider rabbitMqConnectionProvider, IServiceScopeFactory scopeFactory, ILogger<Worker> logger) : ConsumerBase(rabbitMqConnectionProvider, scopeFactory, logger)
    {
        private const int GenerationWindowInDays = 180;

        protected override async Task HandleAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            await using var scope = CreateScope();
            var taskService = scope.ServiceProvider.GetRequiredService<IPersonalTaskService>();

            var taskMessage = message.ExtractMessage<GenerateCurrentTasksMessage>();

            if (taskMessage is null)
            {
                logger.LogWarning(
                    "Message {MessageId} is not a valid GenerateCurrentTasksMessage; occurrence generation was skipped",
                    message.Id);
                return;
            }

            var parentTask = await taskService.GetTaskByIdAsync(taskMessage.ParentTaskId);

            if (parentTask is null)
            {
                logger.LogWarning(
                    "Parent task {ParentTaskId} was not found; occurrence generation was skipped",
                    taskMessage.ParentTaskId);
                return;
            }

            if (parentTask.TaskType != ETaskType.Current || string.IsNullOrWhiteSpace(parentTask.SchedluedCron))
            {
                logger.LogWarning(
                    "Task {ParentTaskId} is not a valid recurring task; occurrence generation was skipped",
                    taskMessage.ParentTaskId);
                return;
            }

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
                       nextOccurrence <= generationLimit && nextOccurrence.Year == limitYear)
                {
                    previousOccurrence = nextOccurrence;

                    cancellationToken.ThrowIfCancellationRequested();

                    var result = await taskService.AddPersonalTaskAsync(CreateOccurrence(parentTask, nextOccurrence, now));
                    if (!result.IsSuccess)
                    {
                        skippedCount++;
                        logger.LogWarning(
                            "Occurrence {OccurrenceTimestamp} for parent task {ParentTaskId} was skipped: {Reason}",
                            nextOccurrence,
                            taskMessage.ParentTaskId,
                            result.Message);
                        continue;
                    }

                    generatedCount++;
                }
            }
            catch (CronFormatException exception)
            {
                logger.LogWarning(
                    exception,
                    "Task {ParentTaskId} has an invalid cron expression; occurrence generation was skipped",
                    taskMessage.ParentTaskId);
                return;
            }

            logger.LogInformation(
                "Generated {OccurrenceCount} occurrences and skipped {SkippedCount} for parent task {ParentTaskId}",
                generatedCount,
                skippedCount,
                taskMessage.ParentTaskId);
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
            if (parentTask.StartTimestamp is not { } parentStart || parentTask.EndTimestamp is not { } parentEnd)
                return null;

            return occurrenceStart.Add(parentEnd - parentStart);
        }
    }
}
