using Microsoft.EntityFrameworkCore;
using myspace.application.interfaces;
using myspace.application.models.results;
using myspace.database.entities;
using myspace.database.interfaces;
using myspace.domain.enums;
using myspace.shared.RabbitMQ.interfaces;
using myspace.shared.Statics;

namespace myspace.application.services
{
    public class PersonalTaskService(IPersonalTaskRepository personalTaskRepository, IRabbitMqService rabbitMqService) : IPersonalTaskService
    {
        private readonly IPersonalTaskRepository _personalTaskRepository = personalTaskRepository;
        private readonly IRabbitMqService _rabbitMqService = rabbitMqService;
        public async Task<PersonalTaskResult> AddPersonalTaskAsync(PersonalTask task)
        {
            task.StartTimestamp ??= DateTime.Now;

            var existingTasks = await _personalTaskRepository.GetConflictTasksAsync(task.StartTimestamp.GetValueOrDefault(), task.EndTimestamp);

            if (existingTasks.Any())
            {
                return new PersonalTaskResult(false, "Task conflicts with existing tasks.", existingTasks);
            }

            await _personalTaskRepository.AddAsync(task);

            return new PersonalTaskResult(true, "Task added successfully.");
        }

        public async Task<PersonalTaskResult> AddCurrentTaskAsync(PersonalTask task)
        {
            await AddPersonalTaskAsync(task);

            if(task.ParentTaskId == null || task.ParentTaskId == Guid.Empty)
            {
                await _rabbitMqService.PublishAsync(QueuesConfigurations.Names.AddCurrentTasksQueue, task);
            }

            return new PersonalTaskResult(true, "Task added successfully, the others current tasks is being added.");
        }

        public async Task<PersonalTaskResult> UpdatePersonalTaskAsync(PersonalTask task, CancellationToken cancellationToken = default)
        {
            var existingTasks = await _personalTaskRepository.GetConflictTasksAsync(task.StartTimestamp.GetValueOrDefault(), task.EndTimestamp, cancellationToken);

            if (existingTasks.Any(t => t.Id != task.Id))
            {
                return new PersonalTaskResult(false, "Task conflicts with existing tasks.", existingTasks);
            }

            await _personalTaskRepository.UpdateAsync(task);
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
            await _personalTaskRepository.DeleteTasksAsync(tasks, cancellationToken);
        }
    }
}
