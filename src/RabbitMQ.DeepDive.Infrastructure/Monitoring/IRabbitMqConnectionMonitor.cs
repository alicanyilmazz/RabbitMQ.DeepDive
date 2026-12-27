using RabbitMQ.Client;

namespace RabbitMQ.DeepDive.Infrastructure.Monitoring;

public interface IRabbitMqConnectionMonitor
{
    void Attach(IConnection connection);

    void Detach(IConnection connection);
}