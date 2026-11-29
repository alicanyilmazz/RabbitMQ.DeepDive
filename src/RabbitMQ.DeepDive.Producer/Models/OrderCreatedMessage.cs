namespace RabbitMQ.DeepDive.Producer.Models;

public sealed record OrderCreatedMessage(
    int OrderId,
    string CustomerId,
    decimal Amount,
    string Currency,
    DateTimeOffset CreatedAt
);