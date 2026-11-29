namespace RabbitMQ.DeepDive.Consumer.Configuration;

public sealed class DefaultExchangeOptions
{
    public const string SectionName = "DefaultExchange";

    public string QueueName { get; set; } = string.Empty;
}