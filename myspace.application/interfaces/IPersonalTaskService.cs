using myspace.application.models.results;
using myspace.database.entities;
using myspace.domain.enums;

namespace myspace.application.interfaces
{
    public interface IPersonalTaskService
    {
        Task<PersonalTaskResult> AddPersonalTaskAsync(PersonalTask task);
        Task<IEnumerable<PersonalTask>> GetTodayTasksAsync(CancellationToken cancellationToken = default);
        Task<int> GetTodayTasksCountAsync(CancellationToken cancellationToken = default);
        Task<IEnumerable<PersonalTask>> GetTodayPendingTasksAsync(CancellationToken cancellationToken = default);
        Task<int> GetTodayPendingTasksCountAsync(CancellationToken cancellationToken = default);
        Task<IEnumerable<PersonalTask>> GetWindowTasksAsync(EWindowPeriod? eWindowPeriod = EWindowPeriod.ThisWeek, CancellationToken cancellationToken = default);
        Task<IEnumerable<PersonalTask>> GetNextPeriodTasksAsync(ENextPeriod eNextPeriod, CancellationToken cancellationToken = default);
    }
}