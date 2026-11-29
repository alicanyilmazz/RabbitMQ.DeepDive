using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RabbitMQ.DeepDive.Infrastructure.Connections;
using RabbitMQ.DeepDive.Infrastructure.DependencyInjection;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });

builder.Services.AddRabbitMqInfrastructure(builder.Configuration);

using IHost host = builder.Build();

await host.StartAsync();

try
{
    var connectionProvider = host.Services.GetRequiredService<IRabbitMqConnectionProvider>();

    // First connection request
    var connection1 = await connectionProvider.GetConnectionAsync();

    Console.WriteLine($"Connection IsOpen: {connection1.IsOpen}");

    // Second connection request
    var connection2 = await connectionProvider.GetConnectionAsync();

    Console.WriteLine($"Same Connection Instance: {ReferenceEquals(connection1, connection2)}");

    Console.WriteLine();
    Console.WriteLine("Press ENTER to close the application...");
    Console.ReadLine();
}
finally
{
    await host.StopAsync();
}