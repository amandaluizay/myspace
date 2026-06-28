namespace myspace.database.interfaces
{
    public interface IEntity
    {
        public Guid Id { get; set; }
        public DateTime CreatedTimestamp { get; set; }
        public DateTime ModifiedTimestamp { get; set;}
        public DateTime DeletedTimestamp { get; set; }
    }
}
