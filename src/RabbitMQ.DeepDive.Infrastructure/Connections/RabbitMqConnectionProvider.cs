using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace RabbitMQ.DeepDive.Infrastructure.Connections;

public sealed class RabbitMqConnectionProvider
    : IRabbitMqConnectionProvider, IAsyncDisposable
{
    private readonly IConnectionFactory _connectionFactory;
    private readonly ILogger<RabbitMqConnectionProvider> _logger;

    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private IConnection? _connection;
    private bool _disposed;

    public RabbitMqConnectionProvider(IConnectionFactory connectionFactory, ILogger<RabbitMqConnectionProvider> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_connection is not null)
            {
                return _connection;
            }

            _logger.LogInformation("Creating RabbitMQ connection...");

            _connection = await _connectionFactory.CreateConnectionAsync(cancellationToken);

            _logger.LogInformation("RabbitMQ connection established successfully.");

            return _connection;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _semaphore.WaitAsync();

        try
        {
            if (_disposed)
                return;

            _disposed = true;

            if (_connection is null)
                return;

            var connection = _connection;

            _connection = null;

            _logger.LogInformation("Disposing RabbitMQ connection...");

            await connection.DisposeAsync();

            _logger.LogInformation("RabbitMQ connection disposed successfully.");
        }
        finally
        {
            _semaphore.Release();
        }
    }
}