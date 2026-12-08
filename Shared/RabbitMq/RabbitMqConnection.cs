using Microsoft.Extensions.Configuration;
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

    public static async Task<RabbitMqConnection> InitializeConnectionAsync(IConfiguration config)
    {
        var factory = new ConnectionFactory
        {
            HostName = config["RabbitMQ:Host"]!,
            ConsumerDispatchConcurrency =
                config.GetValue<ushort>(
                    "RabbitMQ:ConsumerDispatchConcurrency")
        };
        var connection = await factory.CreateConnectionAsync();
        
        return new RabbitMqConnection(connection);
    }
    
    public Task<IChannel> CreateChannelAsync(CancellationToken cancellationToken = default) => 
        _connection.CreateChannelAsync(options: null, cancellationToken: cancellationToken);

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
            await _connection.DisposeAsync();
    }
}