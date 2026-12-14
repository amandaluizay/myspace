using Microsoft.EntityFrameworkCore;
using myspace.application.interfaces;
using myspace.application.models.results;
using myspace.database.entities;
using myspace.database.interfaces;
using myspace.domain.enums;
using myspace.shared.RabbitMQ.messages;
using myspace.shared.Statics;
using System.Text.Json;

namespace myspace.application.services
{
    public class PersonalTaskService(
        IPersonalTaskRepository personalTaskRepository,
        IRepository<OutboxMessage> outboxRepository,
        INotificationService notificationService) : IPersonalTaskService
    {
        private readonly IPersonalTaskRepository _personalTaskRepository = personalTaskRepository;
        private readonly IRepository<OutboxMessage> _outboxRepository = outboxRepository;
        private readonly INotificationService _notificationService = notificationService;

        public async Task<PersonalTask?> GetTaskByIdAsync(Guid taskId)
        {
            return await _personalTaskRepository.GetByIdAsync(taskId);
        }

        public async Task<PersonalTaskResult> AddPersonalTaskAsync(PersonalTask task)
        {
            var existingTasks = task.StartTimestamp.HasValue
                ? await _personalTaskRepository.GetConflictTasksAsync(task.StartTimestamp.Value, task.EndTimestamp)
                : [];

            if (existingTasks.Any())
            {
                return new PersonalTaskResult(false, "Task conflicts with existing tasks.", existingTasks);
            }

            await _personalTaskRepository.AddAsync(task);
            await _notificationService.EnsureForTaskAsync(task);

            return new PersonalTaskResult(true, "Task added successfully.");
        }

        public async Task<PersonalTaskResult> AddCurrentTaskAsync(PersonalTask task)
        {
            var result = await AddPersonalTaskAsync(task);

            if (!result.IsSuccess)
                return result;

            if (task.TaskType == ETaskType.Current && (task.ParentTaskId is null || task.ParentTaskId == Guid.Empty))
            {
                var now = DateTime.UtcNow;
                var message = new GenerateCurrentTasksMessage(task.Id);
                var outboxMessage = new OutboxMessage
                {
                    Id = Guid.NewGuid(),
                    Name = nameof(GenerateCurrentTasksMessage),
                    Type = nameof(GenerateCurrentTasksMessage),
                    RoutingKey = QueuesConfigurations.Names.AddCurrentTasksQueue,
                    Payload = JsonSerializer.Serialize(message),
                    CreatedTimestamp = now,
                    ModifiedTimestamp = now,
                    Status = EProcessStatus.New
                };

                await _outboxRepository.AddAsync(outboxMessage);
            }

            return new PersonalTaskResult(
                   true,
                   "Task added successfully; its occurrences were queued for generation.");
        }

        public async Task<PersonalTaskResult> UpdatePersonalTaskAsync(PersonalTask task, CancellationToken cancellationToken = default)
        {
            var existingTasks = task.StartTimestamp.HasValue
                ? await _personalTaskRepository.GetConflictTasksAsync(task.StartTimestamp.Value, task.EndTimestamp, cancellationToken)
                : [];

            if (existingTasks.Any(t => t.Id != task.Id))
            {
                return new PersonalTaskResult(false, "Task conflicts with existing tasks.", existingTasks);
            }

            await _personalTaskRepository.UpdateAsync(task);
            await _notificationService.EnsureForTaskAsync(task, cancellationToken);
            return new PersonalTaskResult(true, "Task updated successfully.");
        }

        public async Task<IEnumerable<PersonalTask>> GetTodayTasksAsync(CancellationToken cancellationToken = default)
        {
            return await _personalTaskRepository.GetTodayTasksAsync(cancellationToken);
        }

        public async Task<IEnumerable<PersonalTask>> GetAllTasksAsync(CancellationToken cancellationToken = default)
        {
            return await _personalTaskRepository.GetAsync();
        }

        public async Task<int> GetTodayTasksCountAsync(CancellationToken cancellationToken = default)
        {
            var count = await _personalTaskRepository.GetTodayTasksCountAsync(cancellationToken);
            return count;
        }

        public async Task<IEnumerable<PersonalTask>> GetTodayPendingTasksAsync(CancellationToken cancellationToken = default)
        {
            return await _personalTaskRepository.GetTodayPendingTasksAsync(cancellationToken);
        }

        public async Task<int> GetTodayPendingTasksCountAsync(CancellationToken cancellationToken = default)
        {
            var count = await _personalTaskRepository.GetTodayPendingTasksCountAsync(cancellationToken);
            return count;
        }

        public async Task<IEnumerable<PersonalTask>> GetTasksForDateAsync(DateTime date, CancellationToken cancellationToken = default)
        {
            return await _personalTaskRepository.GetTasksForDateAsync(date, cancellationToken);
        }

        public async Task<IEnumerable<PersonalTask>> GetWindowTasksAsync(EWindowPeriod? eWindowPeriod = EWindowPeriod.ThisWeek, CancellationToken cancellationToken = default)
        {
            return await _personalTaskRepository.GetWindowTasksAsync(eWindowPeriod, cancellationToken);
        }

        public async Task<IEnumerable<PersonalTask>> GetNextPeriodTasksAsync(ENextPeriod eNextPeriod, CancellationToken cancellationToken = default)
        {
            return await _personalTaskRepository.GetNextPeriodTasksAsync(eNextPeriod, cancellationToken);
        }

        public async Task<IEnumerable<PersonalTask>> GetConflictTasksAsync(DateTime startDate, DateTime? endDate = null, CancellationToken cancellationToken = default)
        {
            return await _personalTaskRepository.GetConflictTasksAsync(startDate, endDate, cancellationToken);
        }

        public async Task<IEnumerable<PersonalTask>> GetMonthTasksAsync(int month, CancellationToken cancellationToken = default)
        {
            return await _personalTaskRepository.GetMonthTasksQueryable(month).ToListAsync(cancellationToken);
        }

        public async Task DeleteTasksAsync(IEnumerable<Guid> tasks, CancellationToken cancellationToken = default)
        {
            var taskIds = tasks.Distinct().ToArray();
            await _personalTaskRepository.DeleteTasksAsync(taskIds, cancellationToken);
        }

        public async Task QueueTaskDeletionAsync(
            Guid taskId,
            CancellationToken cancellationToken = default)
        {
            if (!await _personalTaskRepository.AnyAsync(taskId))
                return;

            var now = DateTime.UtcNow;
            var message = new DeleteTaskMessage(taskId);
            await _outboxRepository.AddAsync(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Name = nameof(DeleteTaskMessage),
                Type = nameof(DeleteTaskMessage),
                RoutingKey = QueuesConfigurations.Names.DeleteTaskQueue,
                Payload = JsonSerializer.Serialize(message),
                CreatedTimestamp = now,
                ModifiedTimestamp = now,
                Status = EProcessStatus.New
            });
        }

        public Task<IReadOnlyList<Guid>> GetCurrentTaskFamilyIdsAsync(
            Guid taskId,
            CancellationToken cancellationToken = default) =>
            _personalTaskRepository.GetCurrentTaskFamilyIdsAsync(taskId, cancellationToken);
    }
}
