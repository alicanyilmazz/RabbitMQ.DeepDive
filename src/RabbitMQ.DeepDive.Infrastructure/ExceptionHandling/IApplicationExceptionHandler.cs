namespace RabbitMQ.DeepDive.Infrastructure.ExceptionHandling;

public interface IApplicationExceptionHandler
{
    ApplicationExitCode Handle(Exception exception);
}