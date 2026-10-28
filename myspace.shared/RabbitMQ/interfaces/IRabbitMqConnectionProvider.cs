using RabbitMQ.Client;

namespace myspace.shared.RabbitMQ.interfaces
{
    public interface IRabbitMqConnectionProvider
    {
        Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken = default);
    }
}