namespace myspace.shared.RabbitMQ.configuration
{
    public class RabbitMqConfig
    {
        public required string HostName { get; set; }
        public required int Port { get; set; }
        public required string UserName { get; set; }
        public required string Password { get; set; }
    }
}
