namespace myspace.shared.RabbitMQ.interfaces
{
    public interface IRabbitMqService
    {
        Task PublishAsync(string routingKey, object body, bool mandatory = false, string exchange = "", CancellationToken cancellationToken = default);
    }
}