using RabbitMQ.Client;

namespace RabbitMQ.DeepDive.Infrastructure.Connections;

public interface IRabbitMqConnectionProvider
{
    Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken = default);
}