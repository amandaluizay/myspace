using Cronos;
using myspace.application.helpers;
using myspace.database.entities;
using myspace.domain.enums;
using myspace.shared.RabbitMQ.interfaces;
using myspace.shared.RabbitMQ.messages;
using myspace.shared.Statics;
using worker.attributes;
using worker.consumers.@base;
using myspace.application.extensions;
using myspace.application.interfaces;

namespace worker.consumers
{
    [QueueConsumer(QueuesConfigurations.Names.AddCurrentTasksQueue)]
    public sealed class Worker(IRabbitMqConnectionProvider rabbitMqConnectionProvider, IServiceScopeFactory scopeFactory, ILogger<Worker> logger) : ConsumerBase(rabbitMqConnectionProvider, scopeFactory, logger)
    {
        private const int GenerationWindowInDays = 180;

        protected override async Task HandleAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            await using var scope = CreateScope();
            var taskRepository = scope.ServiceProvider.GetRequiredService<IPersonalTaskService>();

            var taskMessage = message.ExtractMessage<GenerateCurrentTasksMessage>();

            if(taskMessage == null) {

                logger.LogWarning(
                    "Message {MessageId} is not a valid GenerateCurrentTasksMessage; occurrence generation was skipped",
                    message.Id);
                return;
            }

            var parentTask = await taskRepository.GetTaskByIdAsync(taskMessage.ParentTaskId);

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

            var occurrences = new List<PersonalTask>();
            var previousOccurrence = firstOccurrence;
            var timeZone = TimeZoneInfo.Local;
            var now = DateTime.Now;
            List<string> errors = new List<string>();

            try
            {
                while (CronHelper.GetNextRun(parentTask.SchedluedCron, previousOccurrence, timeZone) is { } nextOccurrence &&
                       nextOccurrence <= generationLimit && nextOccurrence.Year == limitYear)
                {
                    previousOccurrence = nextOccurrence;

                    var result = await taskRepository.AddPersonalTaskAsync(CreateOccurrence(parentTask, nextOccurrence, now));
                    if (!result.IsSuccess)
                    {
                        errors.Add(result.Message + "; ");
                    }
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
                "Generated {OccurrenceCount} occurrences for parent task {ParentTaskId}",
                occurrences.Count,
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
            Notes = parentTask.Notes,
            ParentTaskId = parentTask.Id,
            CreatedTimestamp = now,
            ModifiedTimestamp = now
        };
    }
}
