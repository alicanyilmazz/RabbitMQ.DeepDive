namespace RabbitMQ.DeepDive.Infrastructure.ExceptionHandling;

public enum ApplicationExitCode
{
    Success = 0,

    UnexpectedError = 1,

    ConnectionFailed = 2,

    AuthenticationFailed = 3,

    ConfigurationError = 4,

    OperationCancelled = 5,

    Timeout = 6,

    AuthorizationFailed = 7
}