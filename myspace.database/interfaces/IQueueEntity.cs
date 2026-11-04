using myspace.domain.enums;

namespace myspace.database.interfaces
{
    public interface IQueueEntity : IEntity
    {
        EProcessStatus Status { get; set; }
    }
}
