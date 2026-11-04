using myspace.database.interfaces;

namespace myspace.database.entities.shared
{
    public abstract class BaseEntity : IEntity
    {
        public Guid Id { get; set; }
        public DateTime CreatedTimestamp { get; set; }
        public DateTime ModifiedTimestamp { get; set; }
        public DateTime DeletedTimestamp { get; set; }
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
    }
}
