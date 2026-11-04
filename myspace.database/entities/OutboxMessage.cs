using myspace.database.entities.shared;
using myspace.domain.enums;

namespace myspace.database.entities
{
    public sealed class OutboxMessage : BaseEntity
    {
        public string Type { get; set; } = null!;
        public string Exchange { get; set; } = string.Empty;
        public string RoutingKey { get; set; } = null!;
        public string Payload { get; set; } = null!;
        public DateTime? NextAttemptAtUtc { get; set; }
        public EProcessStatus Status { get; set; }
        public DateTime? StartTimestamp { get; set; }
        public DateTime? EndTimestamp { get; set; }
        public int Attempts { get; set; }
        public string? Error { get; set; }
    }
}
