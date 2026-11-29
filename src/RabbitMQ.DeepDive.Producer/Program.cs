using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RabbitMQ.DeepDive.Infrastructure.Connections;
using RabbitMQ.DeepDive.Infrastructure.DependencyInjection;
using RabbitMQ.DeepDive.Producer.Configuration;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });

builder.Services.AddRabbitMqInfrastructure(builder.Configuration);

builder.Services
    .AddOptions<DefaultExchangeOptions>()
    .Bind(builder.Configuration
    .GetSection(DefaultExchangeOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.QueueName), "DefaultExchange:QueueName is required.")
    .ValidateOnStart();

using IHost host = builder.Build();

await host.StartAsync();

try
{
    var connectionProvider = host.Services.GetRequiredService<IRabbitMqConnectionProvider>();

    var options = host.Services.GetRequiredService<IOptions<DefaultExchangeOptions>>().Value;

    var connection = await connectionProvider.GetConnectionAsync();

    Console.WriteLine($"Connection IsOpen: {connection.IsOpen}");

    await using var channel = await connection.CreateChannelAsync();

    Console.WriteLine($"Channel IsOpen: {channel.IsOpen}");

    var queue = await channel.QueueDeclareAsync(
        queue: options.QueueName,
        durable: true,
        exclusive: false,
        autoDelete: false,
        arguments: null);

    Console.WriteLine($"Queue Created: {queue.QueueName}");
    Console.WriteLine($"Message Count: {queue.MessageCount}");
    Console.WriteLine($"Consumer Count: {queue.ConsumerCount}");

    Console.WriteLine();
    Console.WriteLine("Press ENTER to exit...");

    Console.ReadLine();
}
finally
{
    await host.StopAsync();
}