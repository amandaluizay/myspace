using myspace.database.entities;
using myspace.domain.enums;

namespace myspace.database.interfaces
{
    public interface IPersonalTaskRepository : IRepository<PersonalTask>
    {
        IQueryable<PersonalTask> GetTodayTasksQueryable();
        Task<IEnumerable<PersonalTask>> GetTodayTasksAsync(CancellationToken cancellationToken = default);
        Task<int> GetTodayTasksCountAsync(CancellationToken cancellationToken = default);
        Task<IEnumerable<PersonalTask>> GetTodayPendingTasksAsync(CancellationToken cancellationToken = default);
        Task<int> GetTodayPendingTasksCountAsync(CancellationToken cancellationToken = default);
        Task<IEnumerable<PersonalTask>> GetTasksForDateAsync(DateTime date, CancellationToken cancellationToken = default);
        Task<IEnumerable<PersonalTask>> GetWindowTasksAsync(EWindowPeriod? eWindowPeriod = EWindowPeriod.ThisWeek, CancellationToken cancellationToken = default);
        Task<IEnumerable<PersonalTask>> GetConflictTasksAsync(DateTime startDate, DateTime? endDate = null, CancellationToken cancellationToken = default);
        Task<IEnumerable<PersonalTask>> GetNextPeriodTasksAsync(ENextPeriod eNextPeriod, CancellationToken cancellationToken = default);
        IQueryable<PersonalTask> GetMonthTasksQueryable(int month);
        Task<IReadOnlyList<Guid>> GetCurrentTaskFamilyIdsAsync(Guid parentTaskId, CancellationToken cancellationToken = default);
        Task DeleteTasksAsync(IEnumerable<Guid> tasks, CancellationToken cancellationToken = default);
    }
}
