using Microsoft.EntityFrameworkCore;
using Cronos;
using myspace.application.helpers;
using myspace.database.entities;
using myspace.database.interfaces;
using myspace.domain.enums;
using myspace.shared.RabbitMQ.interfaces;
using myspace.shared.RabbitMQ.messages;
using myspace.shared.Statics;
using worker.attributes;
using worker.consumers.@base;

namespace worker.consumers
{
    [QueueConsumer(QueuesConfigurations.Names.AddCurrentTasksQueue)]
    public sealed class Worker(IRabbitMqConnectionProvider rabbitMqConnectionProvider, IServiceScopeFactory scopeFactory, ILogger<Worker> logger) : ConsumerBase<GenerateCurrentTasksMessage>(rabbitMqConnectionProvider, scopeFactory, logger)
    {
        private const int GenerationWindowInDays = 365;

        protected override async Task HandleAsync(GenerateCurrentTasksMessage message, CancellationToken cancellationToken)
        {
            await using var scope = CreateScope();
            var taskRepository = scope.ServiceProvider.GetRequiredService<IRepository<PersonalTask>>();
            var parentTask = await taskRepository.GetByIdAsync(message.ParentTaskId);

            if (parentTask is null)
            {
                logger.LogWarning(
                    "Parent task {ParentTaskId} was not found; occurrence generation was skipped",
                    message.ParentTaskId);
                return;
            }

            if (parentTask.TaskType != ETaskType.Current || string.IsNullOrWhiteSpace(parentTask.SchedluedCron))
            {
                logger.LogWarning(
                    "Task {ParentTaskId} is not a valid recurring task; occurrence generation was skipped",
                    message.ParentTaskId);
                return;
            }

            var firstOccurrence = parentTask.StartTimestamp ?? parentTask.CreatedTimestamp;
            var generationLimit = firstOccurrence.AddDays(GenerationWindowInDays);
            var existingOccurrenceTimestamps = await taskRepository.Entities
                .AsNoTracking()
                .Where(task => task.ParentTaskId == parentTask.Id && task.StartTimestamp != null)
                .Select(task => task.StartTimestamp!.Value)
                .ToListAsync(cancellationToken);
            var existingOccurrences = existingOccurrenceTimestamps.ToHashSet();

            var occurrences = new List<PersonalTask>();
            var previousOccurrence = firstOccurrence;
            var timeZone = TimeZoneInfo.Local;
            var now = DateTime.Now;

            try
            {
                while (CronHelper.GetNextRun(parentTask.SchedluedCron, previousOccurrence, timeZone) is { } nextOccurrence &&
                       nextOccurrence <= generationLimit)
                {
                    previousOccurrence = nextOccurrence;
                    if (!existingOccurrences.Add(nextOccurrence))
                        continue;

                    occurrences.Add(CreateOccurrence(parentTask, nextOccurrence, now));
                }
            }
            catch (CronFormatException exception)
            {
                logger.LogWarning(
                    exception,
                    "Task {ParentTaskId} has an invalid cron expression; occurrence generation was skipped",
                    message.ParentTaskId);
                return;
            }

            if (occurrences.Count > 0)
            {
                await taskRepository.AddRangeAsync(occurrences);
            }

            logger.LogInformation(
                "Generated {OccurrenceCount} occurrences for parent task {ParentTaskId}",
                occurrences.Count,
                message.ParentTaskId);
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
            Notes = parentTask.Notes,
            ParentTaskId = parentTask.Id,
            CreatedTimestamp = now,
            ModifiedTimestamp = now
        };
    }
}
