using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.DeepDive.Infrastructure.Connections;

namespace RabbitMQ.DeepDive.Infrastructure.Channels;

public sealed class RabbitMqChannelFactory : IRabbitMqChannelFactory
{
    private readonly IRabbitMqConnectionProvider _connectionProvider;
    private readonly ILogger<RabbitMqChannelFactory> _logger;

    public RabbitMqChannelFactory(IRabbitMqConnectionProvider connectionProvider, ILogger<RabbitMqChannelFactory> logger)
    {
        _connectionProvider = connectionProvider;
        _logger = logger;
    }

    public async Task<IChannel> CreateChannelAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating RabbitMQ channel...");

        var connection = await _connectionProvider.GetConnectionAsync(cancellationToken);

        var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        _logger.LogInformation("RabbitMQ channel created. ChannelNumber: {ChannelNumber}, IsOpen: {IsOpen}", channel.ChannelNumber, channel.IsOpen);

        return channel;
    }
}