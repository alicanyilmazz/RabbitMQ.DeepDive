using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.DeepDive.Infrastructure.Configuration;

namespace RabbitMQ.DeepDive.Infrastructure.Connections;

public sealed class RabbitMqConnectionProvider : IRabbitMqConnectionProvider, IDisposable
{
    private readonly ConnectionFactory _connectionFactory;
    private readonly ILogger<RabbitMqConnectionProvider> _logger;
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private IConnection? _connection;

    public RabbitMqConnectionProvider(IOptions<RabbitMqOptions> options, ILogger<RabbitMqConnectionProvider> logger)
    {
        _logger = logger;

        var settings = options.Value;

        _connectionFactory = new ConnectionFactory
        {
            HostName = settings.HostName,
            Port = settings.Port,
            UserName = settings.UserName,
            Password = settings.Password,
            VirtualHost = settings.VirtualHost,
            AutomaticRecoveryEnabled = settings.AutomaticRecoveryEnabled,
            TopologyRecoveryEnabled = settings.TopologyRecoveryEnabled
        };
    }

    public async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (_connection is not null)
            return _connection;

        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            if (_connection is not null)
                return _connection;

            _logger.LogInformation("Connecting to RabbitMQ: {Host}:{Port}", _connectionFactory.HostName, _connectionFactory.Port);

            _connection = await _connectionFactory.CreateConnectionAsync(cancellationToken);

            _logger.LogInformation("RabbitMQ connection established successfully.");

            return _connection;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public void Dispose()
    {
        _connection?.Dispose();
        _semaphore.Dispose();
    }
}