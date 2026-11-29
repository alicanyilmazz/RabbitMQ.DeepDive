using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RabbitMQ.DeepDive.Infrastructure.Connections;
using RabbitMQ.DeepDive.Infrastructure.DependencyInjection;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

builder.Services.AddRabbitMqInfrastructure(builder.Configuration);

using IHost host = builder.Build();

await host.StartAsync();

try
{
    var connectionProvider = host.Services.GetRequiredService<IRabbitMqConnectionProvider>();

    var connection = await connectionProvider.GetConnectionAsync();

    Console.WriteLine("Consumer connected to RabbitMQ!");
    Console.WriteLine($"Connection IsOpen: {connection.IsOpen}");

    Console.WriteLine();
    Console.WriteLine("Press ENTER to close the Consumer...");

    Console.ReadLine();
}
finally
{
    await host.StopAsync();
}