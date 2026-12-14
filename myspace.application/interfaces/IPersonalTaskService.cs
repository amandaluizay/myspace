using myspace.application.models.results;
using myspace.database.entities;
using myspace.domain.enums;

namespace myspace.application.interfaces
{
    public interface IPersonalTaskService
    {
        Task<PersonalTaskResult> AddPersonalTaskAsync(PersonalTask task);
        Task<PersonalTask?> GetTaskByIdAsync(Guid taskId);
        Task<IEnumerable<PersonalTask>> GetTodayTasksAsync(CancellationToken cancellationToken = default);
        Task<IEnumerable<PersonalTask>> GetAllTasksAsync(CancellationToken cancellationToken = default);
        Task<int> GetTodayTasksCountAsync(CancellationToken cancellationToken = default);
        Task<IEnumerable<PersonalTask>> GetTodayPendingTasksAsync(CancellationToken cancellationToken = default);
        Task<int> GetTodayPendingTasksCountAsync(CancellationToken cancellationToken = default);
        Task<IEnumerable<PersonalTask>> GetTasksForDateAsync(DateTime date, CancellationToken cancellationToken = default);
        Task<IEnumerable<PersonalTask>> GetWindowTasksAsync(EWindowPeriod? eWindowPeriod = EWindowPeriod.ThisWeek, CancellationToken cancellationToken = default);
        Task<IEnumerable<PersonalTask>> GetNextPeriodTasksAsync(ENextPeriod eNextPeriod, CancellationToken cancellationToken = default);
        Task<IEnumerable<PersonalTask>> GetMonthTasksAsync(int month, CancellationToken cancellationToken = default);
        Task<PersonalTaskResult> UpdatePersonalTaskAsync(PersonalTask task, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<Guid>> GetCurrentTaskFamilyIdsAsync(Guid parentTaskId, CancellationToken cancellationToken = default);
        Task DeleteCurrentTaskAsync(Guid parentTaskId, CancellationToken cancellationToken = default);
        Task DeleteTasksAsync(IEnumerable<Guid> tasks, CancellationToken cancellationToken = default);
        Task<PersonalTaskResult> AddCurrentTaskAsync(PersonalTask task);
    }
}
