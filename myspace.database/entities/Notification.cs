using myspace.database.entities.shared;
using myspace.domain.enums;

namespace myspace.database.entities
{
    public sealed class Notification : BaseEntity
    {
        public Guid PersonalTaskId { get; set; }
        public PersonalTask PersonalTask { get; set; } = null!;
        public DateTime ScheduledTimestamp { get; set; }
        public DateTime? SentTimestamp { get; set; }
        public ENotificationStatus Status { get; set; }
        public int Attempts { get; set; }
        public string? Error { get; set; }
    }
}
