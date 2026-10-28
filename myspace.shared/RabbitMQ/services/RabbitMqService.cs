using myspace.shared.RabbitMQ.interfaces;
using RabbitMQ.Client;

namespace myspace.shared.RabbitMQ.services
{
    public class RabbitMqService : IRabbitMqService
    {
        private readonly IChannel _channel;
        private readonly IRabbitMqConnectionProvider _rabbitMqConnectionProvider;

        public RabbitMqService(IRabbitMqConnectionProvider rabbitMqConnectionProvider)
        {
            _rabbitMqConnectionProvider = rabbitMqConnectionProvider;
            _channel = InitializeChannelAsync().GetAwaiter().GetResult();
        }

        private async Task<IChannel> InitializeChannelAsync()
        {
            var conn = await _rabbitMqConnectionProvider.GetConnectionAsync();
            return await conn.CreateChannelAsync();
        }

        public async Task PublishAsync(string routingKey, object body, bool mandatory = false, string exchange = "", CancellationToken cancellationToken = default)
        {
            var json = System.Text.Json.JsonSerializer.Serialize(body);

            byte[] messageBodyBytes = System.Text.Encoding.UTF8.GetBytes(json);
            var props = new BasicProperties();

            await _channel!.BasicPublishAsync(exchange, routingKey, mandatory, props, messageBodyBytes);
        }
    }
}
