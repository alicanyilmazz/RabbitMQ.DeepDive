namespace RabbitMQ.DeepDive.Infrastructure.Configuration;

public sealed class ConnectionRetryOptions
{
    public const string SectionName = "RabbitMq:ConnectionRetry";

    public bool Enabled { get; set; } = true;

    public int MaxRetryAttempts { get; set; } = 5;

    public int InitialDelaySeconds { get; set; } = 2;

    public int MaxDelaySeconds { get; set; } = 30;

    public bool UseExponentialBackoff { get; set; } = true;

    public bool UseJitter { get; set; } = true;
}