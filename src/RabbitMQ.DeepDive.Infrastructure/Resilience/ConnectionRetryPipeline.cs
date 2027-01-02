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

        var builder = new ResiliencePipelineBuilder();

        if (settings.Enabled)
        {
            builder.AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = settings.MaxRetryAttempts,

                Delay = TimeSpan.FromSeconds(settings.InitialDelaySeconds),

                MaxDelay = TimeSpan.FromSeconds(settings.MaxDelaySeconds),

                BackoffType = settings.UseExponentialBackoff ? DelayBackoffType.Exponential : DelayBackoffType.Constant,
                
                UseJitter = settings.UseJitter,

                ShouldHandle = new PredicateBuilder().Handle<Exception>(RabbitMqExceptionClassifier.IsTransient),

                OnRetry = args =>
                {
                    logger.LogWarning(args.Outcome.Exception, "RabbitMQ connection retry {RetryAttempt}/{MaxRetryAttempts}. " + "Next attempt in {DelaySeconds:F2} seconds.", args.AttemptNumber + 1, settings.MaxRetryAttempts, args.RetryDelay.TotalSeconds);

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