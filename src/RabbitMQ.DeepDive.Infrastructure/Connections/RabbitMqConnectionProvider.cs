using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.DeepDive.Infrastructure.Monitoring;
using RabbitMQ.DeepDive.Infrastructure.Resilience;

namespace RabbitMQ.DeepDive.Infrastructure.Connections;

public sealed class RabbitMqConnectionProvider : IRabbitMqConnectionProvider, IAsyncDisposable
{
    private readonly IConnectionFactory _connectionFactory;
    private readonly ILogger<RabbitMqConnectionProvider> _logger;

    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private IConnection? _connection;
    private bool _disposed;
    private readonly IRabbitMqConnectionMonitor _connectionMonitor;
    private readonly ConnectionRetryPipeline _retryPipeline;
    public RabbitMqConnectionProvider(IConnectionFactory connectionFactory, IRabbitMqConnectionMonitor connectionMonitor, ConnectionRetryPipeline retryPipeline, ILogger<RabbitMqConnectionProvider> logger)
    {
        _connectionFactory = connectionFactory;
        _connectionMonitor = connectionMonitor;
        _retryPipeline = retryPipeline;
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

            try
            {
                _connection = await _retryPipeline.ExecuteAsync(token => _connectionFactory.CreateConnectionAsync(token), cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                _logger.LogInformation("RabbitMQ connection attempt cancelled.");

                throw;
            }
            catch (Exception ex)
            {
                var errorReason = RabbitMqExceptionClassifier.GetErrorReason(ex);

                _logger.LogError(ex, "RabbitMQ connection failed. Error: {ErrorReason}", errorReason);

                throw;
            }

            _connectionMonitor.Attach(_connection);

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

            try
            {
                await connection.DisposeAsync();
            }
            finally
            {
                _connectionMonitor.Detach(connection);
            }

            _logger.LogInformation("RabbitMQ connection disposed successfully.");
        }
        finally
        {
            _semaphore.Release();
        }
    }
}