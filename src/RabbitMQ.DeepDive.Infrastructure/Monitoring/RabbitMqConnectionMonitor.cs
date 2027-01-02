using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.DeepDive.Infrastructure.Resilience;

namespace RabbitMQ.DeepDive.Infrastructure.Monitoring;

public sealed class RabbitMqConnectionMonitor : IRabbitMqConnectionMonitor
{
    private readonly ILogger<RabbitMqConnectionMonitor> _logger;

    public RabbitMqConnectionMonitor(ILogger<RabbitMqConnectionMonitor> logger)
    {
        _logger = logger;
    }

    public void Attach(IConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);

        connection.ConnectionShutdownAsync += OnConnectionShutdownAsync;
        connection.ConnectionBlockedAsync += OnConnectionBlockedAsync;
        connection.ConnectionUnblockedAsync += OnConnectionUnblockedAsync;
        connection.CallbackExceptionAsync += OnCallbackExceptionAsync;
        connection.RecoverySucceededAsync += OnRecoverySucceededAsync;
        connection.ConnectionRecoveryErrorAsync += OnConnectionRecoveryErrorAsync;

        _logger.LogInformation("RabbitMQ connection monitoring attached.");
    }

    public void Detach(IConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);

        connection.ConnectionShutdownAsync -= OnConnectionShutdownAsync;
        connection.ConnectionBlockedAsync -= OnConnectionBlockedAsync;
        connection.ConnectionUnblockedAsync -= OnConnectionUnblockedAsync;
        connection.CallbackExceptionAsync -= OnCallbackExceptionAsync;
        connection.RecoverySucceededAsync -= OnRecoverySucceededAsync;
        connection.ConnectionRecoveryErrorAsync -= OnConnectionRecoveryErrorAsync;

        _logger.LogInformation("RabbitMQ connection monitoring detached.");
    }

    private Task OnConnectionShutdownAsync(object sender, ShutdownEventArgs args)
    {
        var logLevel = args.Initiator == ShutdownInitiator.Application ? LogLevel.Information : LogLevel.Warning;

        _logger.Log(logLevel, "RabbitMQ connection shutdown. " + "Initiator: {Initiator}, " + "ReplyCode: {ReplyCode}, " + "ReplyText: {ReplyText}", args.Initiator, args.ReplyCode, args.ReplyText);

        return Task.CompletedTask;
    }

    private Task OnConnectionBlockedAsync(object sender, ConnectionBlockedEventArgs args)
    {
        _logger.LogWarning("RabbitMQ connection blocked. Reason: {Reason}", args.Reason);

        return Task.CompletedTask;
    }

    private Task OnConnectionUnblockedAsync(object sender, AsyncEventArgs args)
    {
        _logger.LogInformation("RabbitMQ connection unblocked.");

        return Task.CompletedTask;
    }

    private Task OnCallbackExceptionAsync(object sender, CallbackExceptionEventArgs args)
    {
        _logger.LogError(args.Exception, "RabbitMQ connection callback exception occurred.");

        return Task.CompletedTask;
    }

    private Task OnRecoverySucceededAsync(object sender, AsyncEventArgs args)
    {
        _logger.LogInformation("RabbitMQ connection recovered successfully.");

        return Task.CompletedTask;
    }

    private Task OnConnectionRecoveryErrorAsync(object sender, ConnectionRecoveryErrorEventArgs args)
    {
        var errorReason = RabbitMqExceptionClassifier.GetErrorReason(args.Exception);

        _logger.LogWarning("RabbitMQ connection recovery failed. Error: {ErrorReason}", errorReason);

        return Task.CompletedTask;
    }
}