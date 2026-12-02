using RabbitMQ.Client;

namespace Shared.RabbitMq;

public class RabbitMqConnection : IRabbitMqConnection, IAsyncDisposable
{
    private readonly IConnection? _connection;

    public IConnection Connection => _connection!;

    private RabbitMqConnection(IConnection connection)
    {
        _connection = connection;
    }

    public static async Task<RabbitMqConnection> InitializeConnectionAsync()
    {
        var factory = new ConnectionFactory
        {
            HostName = "localhost",
            //HostName = "rabbitmq",
        };
        var connection = await factory.CreateConnectionAsync();
        
        return new RabbitMqConnection(connection);
    }
    
    public Task<IChannel> CreateChannelAsync(
        CancellationToken cancellationToken = default)
        => _connection.CreateChannelAsync(options: null, cancellationToken: cancellationToken);

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
            await _connection.DisposeAsync();
    }
}