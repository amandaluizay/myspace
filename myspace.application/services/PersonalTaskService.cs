using myspace.application.interfaces;
using myspace.application.models.results;
using myspace.database.entities;
using myspace.database.interfaces;
using myspace.domain.enums;

namespace myspace.application.services
{
    public class PersonalTaskService(IPersonalTaskRepository personalTaskRepository) : IPersonalTaskService
    {
        private readonly IPersonalTaskRepository _personalTaskRepository = personalTaskRepository;
        public async Task<PersonalTaskResult> AddPersonalTaskAsync(PersonalTask task)
        {
            task.StartTimestamp ??= DateTime.UtcNow;

            var existingTasks = await _personalTaskRepository.GetConflictTasksAsync(task.StartTimestamp.GetValueOrDefault(), task.EndTimestamp);

            if (existingTasks.Any())
            {
                return new PersonalTaskResult(false, "Task conflicts with existing tasks.", existingTasks);
            }

            await _personalTaskRepository.AddAsync(task);
            return new PersonalTaskResult(true, "Task added successfully.");
        }

        public async Task<IEnumerable<PersonalTask>> GetTodayTasksAsync(CancellationToken cancellationToken = default)
        {
            return await _personalTaskRepository.GetTodayTasksAsync(cancellationToken);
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
    }
}
