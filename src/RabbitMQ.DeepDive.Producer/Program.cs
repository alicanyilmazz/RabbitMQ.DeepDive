using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RabbitMQ.DeepDive.Infrastructure.Configuration;
using RabbitMQ.DeepDive.Infrastructure.DependencyInjection;

var builder = Host.CreateApplicationBuilder(
    new HostApplicationBuilderSettings
    {
        Args = args,
        ContentRootPath = AppContext.BaseDirectory
    });

builder.Services.AddRabbitMqInfrastructure(builder.Configuration);

using IHost host = builder.Build();

await host.StartAsync();

var options = host.Services.GetRequiredService<IOptions<RabbitMqOptions>>().Value;

Console.WriteLine("RabbitMQ Configuration Loaded!");
Console.WriteLine($"Host: {options.HostName}");
Console.WriteLine($"Port: {options.Port}");
Console.WriteLine($"VirtualHost: {options.VirtualHost}");

await host.StopAsync();