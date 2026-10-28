using myspace.database.entities.shared;
using myspace.domain.enums;

namespace myspace.database.entities
{
    public class PersonalTask : BaseEntity
    {
        public ETaskType TaskType { get; set; }
        public ETaskStatus Status { get; set; }
        public ETaskTopic Topic { get; set; }

        // if task its current, the cron
        public string? SchedluedCron { get; set; }

        // date limit to the task be completed
        public DateTime? LimitTimestamp { get; set; }

        // specific date that the task has to happen
        public DateTime? StartTimestamp { get; set; }

        // specific average time for when the task should be completed 
        public DateTime? EndTimestamp { get; set; }

        public string? Notes { get; set; }

        public Guid? RescheduledId { get; set; }
        public PersonalTask? RescheduledTask { get; set; }

        // when the task was actually marked as finalized (completed or not)
        public DateTime? ClosedTimestamp { get; set; }
        public string? ClosedReason { get; set; }

        public Guid? ParentTaskId { get; set; }
        public PersonalTask? ParentTask { get; set; }
    }
}
