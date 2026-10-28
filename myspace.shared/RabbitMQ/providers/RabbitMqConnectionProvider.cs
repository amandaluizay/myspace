using Microsoft.Extensions.Options;
using myspace.shared.RabbitMQ.configuration;
using myspace.shared.RabbitMQ.interfaces;
using RabbitMQ.Client;

namespace myspace.shared.RabbitMQ.providers
{
    internal sealed class RabbitMqConnectionProvider(IOptions<RabbitMqConfig> config)
        : IRabbitMqConnectionProvider, IAsyncDisposable
    {
        private readonly RabbitMqConfig _config = config.Value;
        private readonly SemaphoreSlim _connectionLock = new(1, 1);
        private IConnection? _connection;

        public async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
        {
            var connection = Volatile.Read(ref _connection);

            if (connection is { IsOpen: true })
                return connection;

            await _connectionLock.WaitAsync(cancellationToken);
            try
            {
                connection = _connection;

                if (connection is { IsOpen: true })
                    return connection;

                if (connection is not null)
                {
                    await connection.DisposeAsync();
                }

                connection = await InitializeConnectionAsync(cancellationToken);
                Volatile.Write(ref _connection, connection);

                return connection;
            }
            finally
            {
                _connectionLock.Release();
            }
        }

        private async Task<IConnection> InitializeConnectionAsync(CancellationToken cancellationToken)
        {
            ConnectionFactory factory = new ConnectionFactory();
            factory.UserName = _config.UserName;
            factory.Password = _config.Password;
            factory.HostName = _config.HostName;
            factory.Port = _config.Port;

            return await factory.CreateConnectionAsync(cancellationToken);
        }

        public async Task ResetAsync(string schema, CancellationToken cancellationToken = default)
        {
            _ = schema;

            await _connectionLock.WaitAsync(cancellationToken);
            try
            {
                var connection = _connection;
                Volatile.Write(ref _connection, null);

                if (connection is not null)
                {
                    await connection.DisposeAsync();
                }
            }
            finally
            {
                _connectionLock.Release();
            }
        }

        public async ValueTask DisposeAsync()
        {
            await _connectionLock.WaitAsync();
            try
            {
                var connection = _connection;
                Volatile.Write(ref _connection, null);

                if (connection is not null)
                {
                    await connection.DisposeAsync();
                }
            }
            finally
            {
                _connectionLock.Release();
                _connectionLock.Dispose();
            }
        }
    }
}
