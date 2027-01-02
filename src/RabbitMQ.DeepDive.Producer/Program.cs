using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.DeepDive.Contracts.Models;
using RabbitMQ.DeepDive.Infrastructure.Connections;
using RabbitMQ.DeepDive.Infrastructure.DependencyInjection;
using RabbitMQ.DeepDive.Infrastructure.ExceptionHandling;
using RabbitMQ.DeepDive.Producer.Configuration;
using System.Text.Json;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });

builder.Services.AddRabbitMqInfrastructure(builder.Configuration);

builder.Services
    .AddOptions<DefaultExchangeOptions>()
    .Bind(builder.Configuration
    .GetSection(DefaultExchangeOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.QueueName), "DefaultExchange:QueueName is required.")
    .ValidateOnStart();

using IHost host = builder.Build();

var exceptionHandler = host.Services.GetRequiredService<IApplicationExceptionHandler>();



try
{
    await host.StartAsync();

    var connectionProvider = host.Services.GetRequiredService<IRabbitMqConnectionProvider>();

    var options = host.Services.GetRequiredService<IOptions<DefaultExchangeOptions>>().Value;

    var connection = await connectionProvider.GetConnectionAsync();

    Console.WriteLine($"Connection IsOpen: {connection.IsOpen}");

    await using var channel = await connection.CreateChannelAsync();

    Console.WriteLine($"Channel IsOpen: {channel.IsOpen}");

    var queue = await channel.QueueDeclareAsync(queue: options.QueueName, durable: true, exclusive: false, autoDelete: false, arguments: null);

    var order = new OrderCreatedMessage(OrderId: 1001, CustomerId: "CUST001", Amount: 250.75m, Currency: "TRY", CreatedAt: DateTimeOffset.UtcNow);

    byte[] body = JsonSerializer.SerializeToUtf8Bytes(order);

    var properties = new BasicProperties
    {
        ContentType = "application/json",
        ContentEncoding = "utf-8",
        DeliveryMode = DeliveryModes.Persistent,
        MessageId = Guid.NewGuid().ToString("N"),
        Type = nameof(OrderCreatedMessage)
    };

    await channel.BasicPublishAsync(
    exchange: string.Empty,
    routingKey: options.QueueName,
    mandatory: false,
    basicProperties: properties,
    body: body);

    Console.WriteLine($"Queue Created: {queue.QueueName}");
    Console.WriteLine($"Message Count: {queue.MessageCount}");
    Console.WriteLine($"Consumer Count: {queue.ConsumerCount}");

    Console.WriteLine("Message published!");

    Console.WriteLine($"MessageId: {properties.MessageId}");

    Console.WriteLine($"Exchange: <default>");

    Console.WriteLine($"RoutingKey: {options.QueueName}");

    Console.WriteLine($"Message Body: {JsonSerializer.Serialize(order)}");

    Console.WriteLine();
    Console.WriteLine("Press ENTER to exit...");

    Console.ReadLine();
}
catch (Exception ex)
{
    Environment.ExitCode = (int)exceptionHandler.Handle(ex);
}
finally
{
    await host.StopAsync();
}

