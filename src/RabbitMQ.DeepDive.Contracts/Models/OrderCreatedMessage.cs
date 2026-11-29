namespace RabbitMQ.DeepDive.Contracts.Models;

public sealed record OrderCreatedMessage(
    int OrderId,
    string CustomerId,
    decimal Amount,
    string Currency,
    DateTimeOffset CreatedAt
);