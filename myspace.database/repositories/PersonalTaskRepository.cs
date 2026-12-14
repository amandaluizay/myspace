using Microsoft.EntityFrameworkCore;
using myspace.database.entities;
using myspace.database.interfaces;
using myspace.database.repositories.shared;
using myspace.domain.enums;

namespace myspace.database.repositories
{
    public class PersonalTaskRepository(MySpaceDbContext mySpaceDbContext) : EFRepository<PersonalTask>(mySpaceDbContext), IPersonalTaskRepository
    {
        #region Today 

        #region All
        public IQueryable<PersonalTask> GetTodayTasksQueryable()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var nextWeek = today.AddDays(7);

            return _dbContext.PersonalTasks
                             .Where(i =>
                                 (i.StartTimestamp >= today &&
                                  i.StartTimestamp < tomorrow)
                                 ||
                                 (i.LimitTimestamp >= today &&
                                  i.LimitTimestamp <= nextWeek))
                             .AsQueryable();
        }

        public IQueryable<PersonalTask> GetMonthTasksQueryable(int month)
        {
            return _dbContext.PersonalTasks
                             .Where(i => i.StartTimestamp.HasValue && i.StartTimestamp.Value.Month == month ||
                                         i.LimitTimestamp.HasValue && i.LimitTimestamp.Value.Month == month ||
                                         i.EndTimestamp.HasValue && i.EndTimestamp.Value.Month == month)
                             .AsQueryable();
        }

        public async Task<IEnumerable<PersonalTask>> GetTodayTasksAsync(CancellationToken cancellationToken = default)
        {
            return await GetTodayTasksQueryable().ToListAsync(cancellationToken);
        }

        public async Task<int> GetTodayTasksCountAsync(CancellationToken cancellationToken = default)
        {
            return await GetTodayTasksQueryable().CountAsync(cancellationToken);
        }
        #endregion

        #region Pending
        public async Task<IEnumerable<PersonalTask>> GetTodayPendingTasksAsync(CancellationToken cancellationToken = default)
        {
            return await GetTodayTasksQueryable().Where(i => i.Status == ETaskStatus.Pending).ToListAsync(cancellationToken);
        }

        public async Task<int> GetTodayPendingTasksCountAsync(CancellationToken cancellationToken = default)
        {
            return await GetTodayTasksQueryable().Where(i => i.Status == ETaskStatus.Pending).CountAsync(cancellationToken);
        }
        #endregion

        #endregion

        public async Task<IEnumerable<PersonalTask>> GetTasksForDateAsync(DateTime date, CancellationToken cancellationToken = default)
        {
            var startOfDay = date.Date;
            var endOfDay = startOfDay.AddDays(1);

            return await _dbContext.PersonalTasks
                                    .Where(task =>
                                        (task.StartTimestamp >= startOfDay && task.StartTimestamp < endOfDay) ||
                                        (task.LimitTimestamp >= startOfDay && task.LimitTimestamp < endOfDay) ||
                                        (task.EndTimestamp >= startOfDay && task.EndTimestamp < endOfDay))
                                    .OrderBy(task => task.StartTimestamp ?? task.LimitTimestamp ?? task.EndTimestamp)
                                    .ThenBy(task => task.Name)
                                    .ToListAsync(cancellationToken);
        }

        public async Task<IEnumerable<PersonalTask>> GetWindowTasksAsync(EWindowPeriod? eWindowPeriod = EWindowPeriod.ThisWeek, CancellationToken cancellationToken = default)
        {
            var today = DateTime.MinValue;

            switch (eWindowPeriod)
            {
                case EWindowPeriod.ThisWeek:
                    today = DateTime.Today;
                    break;
                case EWindowPeriod.LastWeek:
                    today = DateTime.Today.AddDays(-7);
                    break;
            }

            var daysSinceMonday = ((int)today.DayOfWeek + 6) % 7;

            var startOfWeek = today.AddDays(-daysSinceMonday);
            var endOfWeek = startOfWeek.AddDays(7);
            var limitDate = endOfWeek.AddDays(7);

            return await _dbContext.PersonalTasks
                                    .Where(i =>
                                        (i.StartTimestamp >= startOfWeek &&
                                         i.StartTimestamp < endOfWeek) ||
                                        (i.LimitTimestamp >= startOfWeek &&
                                         i.LimitTimestamp < limitDate)
                                        )
                                    .ToListAsync(cancellationToken);
        }

        public async Task<IEnumerable<PersonalTask>> GetConflictTasksAsync(DateTime startDate, DateTime? endDate = null, CancellationToken cancellationToken = default)
        {
            endDate ??= startDate.AddMinutes(10);

            return await _dbContext.PersonalTasks.Where(i => i.StartTimestamp != null &&
                                                             i.StartTimestamp < endDate &&
                                                            (i.EndTimestamp ?? i.StartTimestamp.Value.AddMinutes(10)) > startDate)
                                                 .ToListAsync(cancellationToken);
        }

        public async Task<IEnumerable<PersonalTask>> GetNextPeriodTasksAsync(ENextPeriod eNextPeriod, CancellationToken cancellationToken = default)
        {
            var startDate = DateTime.Now;
            var endDate = DateTime.Now.AddDays((int)eNextPeriod);
            var limitDate = startDate.AddDays(7);

            return await _dbContext.PersonalTasks.Where(i =>
                                                            (i.StartTimestamp >= startDate &&
                                                             i.StartTimestamp <= endDate)
                                                            ||
                                                            (i.LimitTimestamp >= startDate &&
                                                             i.LimitTimestamp <= limitDate))
                                                 .ToListAsync(cancellationToken);
        }

        public async Task DeleteTasksAsync(IEnumerable<Guid> tasks, CancellationToken cancellationToken = default)
        {
            var taskIds = tasks.Distinct().ToArray();
            if (taskIds.Length == 0)
                return;

            await _dbContext.PersonalTasks
                            .Where(task => taskIds.Contains(task.Id))
                            .ExecuteDeleteAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Guid>> GetCurrentTaskFamilyIdsAsync(
            Guid taskId,
            CancellationToken cancellationToken = default)
        {
            var selectedTask = await _dbContext.PersonalTasks
                .AsNoTracking()
                .Where(task => task.Id == taskId)
                .Select(task => new { task.Id, task.ParentTaskId })
                .SingleOrDefaultAsync(cancellationToken);

            if (selectedTask is null)
                return [];

            var parentTaskId = selectedTask.ParentTaskId ?? selectedTask.Id;
            return await _dbContext.PersonalTasks
                .AsNoTracking()
                .Where(task => task.Id == parentTaskId || task.ParentTaskId == parentTaskId)
                .Select(task => task.Id)
                .ToListAsync(cancellationToken);
        }
    }
}
