using RabbitMQ.Client;

namespace RabbitMQ.DeepDive.Infrastructure.Channels;

public interface IRabbitMqChannelFactory
{
    Task<IChannel> CreateChannelAsync(CancellationToken cancellationToken = default);
}