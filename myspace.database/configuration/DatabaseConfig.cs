namespace myspace.database.configuration
{
    public sealed class DatabaseConfig
    {
        public const string SectionName = "Database";

        public string ConnectionString { get; set; } = string.Empty;
    }
}
