using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Retry;
using RabbitMQ.Client;
using RabbitMQ.DeepDive.Infrastructure.Configuration;

namespace RabbitMQ.DeepDive.Infrastructure.Resilience;

public sealed class ConnectionRetryPipeline
{
    private readonly ResiliencePipeline _pipeline;

    public ConnectionRetryPipeline(IOptions<ConnectionRetryOptions> options, ILogger<ConnectionRetryPipeline> logger)
    {
        var settings = options.Value;

        logger.LogInformation(
            "RabbitMQ retry configuration | " +
            "Enabled: {Enabled} | " +
            "MaxRetryAttempts: {MaxRetryAttempts} | " +
            "InitialDelay: {InitialDelay}s | " +
            "MaxDelay: {MaxDelay}s | " +
            "BackoffType: {BackoffType} | " +
            "Jitter: {Jitter}",
            settings.Enabled,
            settings.MaxRetryAttempts,
            settings.InitialDelaySeconds,
            settings.MaxDelaySeconds,
            settings.BackoffType,
            settings.UseJitter);

        var builder = new ResiliencePipelineBuilder();

        if (settings.Enabled)
        {
            builder.AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = settings.MaxRetryAttempts,

                Delay = TimeSpan.FromSeconds(settings.InitialDelaySeconds),

                MaxDelay = TimeSpan.FromSeconds(settings.MaxDelaySeconds),

                BackoffType = settings.BackoffType,

                UseJitter = settings.UseJitter,

                ShouldHandle = new PredicateBuilder().Handle<Exception>(RabbitMqExceptionClassifier.IsTransient),

                OnRetry = args =>
                {
                    var errorReason = args.Outcome.Exception is not null ? RabbitMqExceptionClassifier.GetErrorReason(args.Outcome.Exception) : "Unknown";

                    logger.LogWarning(
                        "RabbitMQ connection retry {RetryAttempt}/{MaxRetryAttempts} " +
                        "| Error: {ErrorReason} " +
                        "| Delay: {DelaySeconds:F2}s",
                        args.AttemptNumber + 1,
                        settings.MaxRetryAttempts,
                        errorReason,
                        args.RetryDelay.TotalSeconds);

                    return default;
                }
            });
        }

        _pipeline = builder.Build();
    }

    public async Task<IConnection> ExecuteAsync(Func<CancellationToken, Task<IConnection>> operation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        return await _pipeline.ExecuteAsync(async token => await operation(token), cancellationToken);
    }
}