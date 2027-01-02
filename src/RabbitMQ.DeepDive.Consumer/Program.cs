using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.DeepDive.Consumer.Configuration;
using RabbitMQ.DeepDive.Contracts.Models;
using RabbitMQ.DeepDive.Infrastructure.Connections;
using RabbitMQ.DeepDive.Infrastructure.DependencyInjection;
using RabbitMQ.DeepDive.Infrastructure.ExceptionHandling;
using System.Text.Json;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });

// Register RabbitMQ infrastructure
builder.Services.AddRabbitMqInfrastructure(builder.Configuration);

// Register default exchange configuration
builder.Services.AddOptions<DefaultExchangeOptions>().Bind(builder.Configuration.GetSection(DefaultExchangeOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.QueueName), "DefaultExchange:QueueName is required.").ValidateOnStart();

using IHost host = builder.Build();

var exceptionHandler = host.Services.GetRequiredService<IApplicationExceptionHandler>();


try
{
    await host.StartAsync();

    // Resolve dependencies
    var connectionProvider = host.Services.GetRequiredService<IRabbitMqConnectionProvider>();

    var options = host.Services.GetRequiredService<IOptions<DefaultExchangeOptions>>().Value;

    // Get RabbitMQ connection
    var connection = await connectionProvider.GetConnectionAsync();

    Console.WriteLine($"Connection IsOpen: {connection.IsOpen}");

    // Create channel
    await using var channel = await connection.CreateChannelAsync();

    Console.WriteLine($"Channel IsOpen: {channel.IsOpen}");

    // Declare queue
    var queue = await channel.QueueDeclareAsync(queue: options.QueueName, durable: true, exclusive: false, autoDelete: false, arguments: null);

    Console.WriteLine($"Queue Name: {queue.QueueName}");
    Console.WriteLine($"Message Count: {queue.MessageCount}");
    Console.WriteLine($"Consumer Count: {queue.ConsumerCount}");

    // Create consumer
    var consumer = new AsyncEventingBasicConsumer(channel);

    // Handle incoming messages
    consumer.ReceivedAsync += (_, eventArgs) =>
    {
        try
        {
            // Deserialize message
            /*
             byte[] body = eventArgs.Body.ToArray();
             string json = Encoding.UTF8.GetString(body);
             var order = JsonSerializer.Deserialize<OrderCreatedMessage>(json);
             */
            var order = JsonSerializer.Deserialize<OrderCreatedMessage>(eventArgs.Body.Span);

            if (order is null)
            {
                Console.WriteLine("Received an invalid message.");
                return Task.CompletedTask;
            }

            Console.WriteLine();
            Console.WriteLine("========== MESSAGE RECEIVED ==========");

            // Message metadata
            Console.WriteLine($"MessageId: {eventArgs.BasicProperties.MessageId}");
            Console.WriteLine($"ContentType: {eventArgs.BasicProperties.ContentType}");
            Console.WriteLine($"ContentEncoding: {eventArgs.BasicProperties.ContentEncoding}");
            Console.WriteLine($"MessageType: {eventArgs.BasicProperties.Type}");
            Console.WriteLine($"DeliveryMode: {eventArgs.BasicProperties.DeliveryMode}");

            // Delivery information
            Console.WriteLine($"Exchange: {eventArgs.Exchange}");
            Console.WriteLine($"RoutingKey: {eventArgs.RoutingKey}");
            Console.WriteLine($"DeliveryTag: {eventArgs.DeliveryTag}");
            Console.WriteLine($"ConsumerTag: {eventArgs.ConsumerTag}");
            Console.WriteLine($"Redelivered: {eventArgs.Redelivered}");

            // Message payload
            Console.WriteLine("------------ ORDER DETAILS -----------");

            Console.WriteLine($"OrderId: {order.OrderId}");
            Console.WriteLine($"CustomerId: {order.CustomerId}");
            Console.WriteLine($"Amount: {order.Amount}");
            Console.WriteLine($"Currency: {order.Currency}");
            Console.WriteLine($"CreatedAt: {order.CreatedAt:O}");

            Console.WriteLine("======================================");
            Console.WriteLine();
        }
        catch (JsonException exception)
        {
            Console.WriteLine($"Message deserialization failed: {exception.Message}");
        }

        return Task.CompletedTask;
    };

    // Start consuming messages
    var consumerTag = await channel.BasicConsumeAsync(queue: options.QueueName, autoAck: true, consumer: consumer);

    Console.WriteLine();
    Console.WriteLine("Consumer started successfully.");
    Console.WriteLine($"Queue: {options.QueueName}");
    Console.WriteLine($"ConsumerTag: {consumerTag}");
    Console.WriteLine();
    Console.WriteLine("Waiting for messages...");
    Console.WriteLine("Press ENTER to exit.");

    Console.ReadLine();

    // Cancel consumer subscription
    await channel.BasicCancelAsync(consumerTag);

    Console.WriteLine("Consumer stopped.");
}
catch (Exception ex)
{
    Environment.ExitCode = (int)exceptionHandler.Handle(ex);
}
finally
{
    await host.StopAsync();
}