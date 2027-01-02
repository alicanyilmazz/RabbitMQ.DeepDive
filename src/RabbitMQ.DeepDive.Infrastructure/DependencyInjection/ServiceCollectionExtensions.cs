using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.DeepDive.Infrastructure.Channels;
using RabbitMQ.DeepDive.Infrastructure.Configuration;
using RabbitMQ.DeepDive.Infrastructure.Connections;
using RabbitMQ.DeepDive.Infrastructure.ExceptionHandling;
using RabbitMQ.DeepDive.Infrastructure.Monitoring;
using RabbitMQ.DeepDive.Infrastructure.Resilience;

namespace RabbitMQ.DeepDive.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRabbitMqInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RabbitMqOptions>()
            .Bind(configuration.GetSection(RabbitMqOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.HostName), "RabbitMq:HostName is required.")
            .Validate(options => options.Port is > 0 and <= 65535, "RabbitMq:Port must be between 1 and 65535.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.UserName), "RabbitMq:UserName is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Password), "RabbitMq:Password is required.")
            .ValidateOnStart();

        services.AddOptions<ConnectionRetryOptions>()
            .Bind(configuration.GetSection(ConnectionRetryOptions.SectionName))
            .Validate(options => Enum.IsDefined(options.BackoffType), "BackoffType must be Constant, Linear or Exponential.")
            .Validate(options => options.MaxRetryAttempts > 0, "MaxRetryAttempts must be greater than zero.")
            .Validate(options => options.InitialDelaySeconds > 0, "InitialDelaySeconds must be greater than zero.")
            .Validate(options => options.MaxDelaySeconds >= options.InitialDelaySeconds, "MaxDelaySeconds must be greater than or equal to InitialDelaySeconds.")
            .ValidateOnStart();

        services.AddSingleton<IConnectionFactory>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<RabbitMqOptions>>().Value;

            return new ConnectionFactory
            {
                HostName = options.HostName,
                Port = options.Port,
                UserName = options.UserName,
                Password = options.Password,
                VirtualHost = options.VirtualHost,
                AutomaticRecoveryEnabled = options.AutomaticRecoveryEnabled,
                TopologyRecoveryEnabled = options.TopologyRecoveryEnabled
            };
        });

        services.AddSingleton<ConnectionRetryPipeline>();
        services.AddSingleton<IApplicationExceptionHandler, ApplicationExceptionHandler>();
        services.AddSingleton<IRabbitMqConnectionMonitor, RabbitMqConnectionMonitor>();
        services.AddSingleton<IRabbitMqConnectionProvider, RabbitMqConnectionProvider>();
        services.AddSingleton<IRabbitMqChannelFactory, RabbitMqChannelFactory>();


        return services;
    }
}
