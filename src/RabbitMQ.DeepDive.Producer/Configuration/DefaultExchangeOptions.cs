namespace RabbitMQ.DeepDive.Producer.Configuration;

public sealed class DefaultExchangeOptions
{
    public const string SectionName = "DefaultExchange";

    public string QueueName { get; set; } = string.Empty;
}