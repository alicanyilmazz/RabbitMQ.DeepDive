using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client.Exceptions;
using RabbitMQ.DeepDive.Infrastructure.Resilience;
using System.Net.Sockets;

namespace RabbitMQ.DeepDive.Infrastructure.ExceptionHandling;

public sealed class ApplicationExceptionHandler : IApplicationExceptionHandler
{
    private readonly ILogger<ApplicationExceptionHandler> _logger;

    public ApplicationExceptionHandler(ILogger<ApplicationExceptionHandler> logger)
    {
        _logger = logger;
    }

    public ApplicationExitCode Handle(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var exitCode = ResolveExitCode(exception);

        var errorReason = RabbitMqExceptionClassifier.GetErrorReason(exception);

        var errorMessage = GetErrorMessage(exitCode);

        if (exitCode == ApplicationExitCode.OperationCancelled)
        {
            _logger.LogInformation("Operation cancelled. ExitCode: {ExitCode}", (int)exitCode);

            return exitCode;
        }

        _logger.LogError("{ErrorMessage} | Reason: {ErrorReason} | ExitCode: {ExitCode}", errorMessage, errorReason, (int)exitCode);

        _logger.LogDebug(exception, "Exception details for {ExceptionType}", exception.GetType().Name);

        return exitCode;
    }

    private static ApplicationExitCode ResolveExitCode(Exception exception)
    {
        if (exception is AggregateException aggregateException)
        {
            var exceptions = aggregateException.Flatten().InnerExceptions;

            if (exceptions.Count == 1)
            {
                return ResolveExitCode(exceptions[0]);
            }

            var exitCodes = exceptions.Select(ResolveExitCode).Distinct().ToArray();

            return exitCodes.Length == 1 ? exitCodes[0] : ApplicationExitCode.UnexpectedError;
        }

        return exception switch
        {
            OptionsValidationException => ApplicationExitCode.ConfigurationError,

            PossibleAuthenticationFailureException => ApplicationExitCode.AuthenticationFailed,

            UnauthorizedAccessException => ApplicationExitCode.AuthorizationFailed,

            TimeoutException => ApplicationExitCode.Timeout,

            OperationCanceledException => ApplicationExitCode.OperationCancelled,

            SocketException => ApplicationExitCode.ConnectionFailed,

            BrokerUnreachableException brokerException => ResolveConnectionError(brokerException),

            ConnectFailureException connectionException => ResolveConnectionError(connectionException),

            _ => ApplicationExitCode.UnexpectedError
        };
    }

    private static ApplicationExitCode ResolveConnectionError(Exception exception)
    {
        if (exception.InnerException is null)
        {
            return ApplicationExitCode.ConnectionFailed;
        }

        var exitCode = ResolveExitCode(exception.InnerException);

        return exitCode == ApplicationExitCode.UnexpectedError ? ApplicationExitCode.ConnectionFailed : exitCode;
    }

    private static string GetErrorMessage(ApplicationExitCode exitCode)
    {
        return exitCode switch
        {
            ApplicationExitCode.ConnectionFailed => "RabbitMQ connection failed.",

            ApplicationExitCode.AuthenticationFailed => "RabbitMQ authentication failed.",

            ApplicationExitCode.ConfigurationError => "Application configuration is invalid.",

            ApplicationExitCode.OperationCancelled => "Operation was cancelled.",

            ApplicationExitCode.Timeout => "Operation timed out.",

            ApplicationExitCode.AuthorizationFailed => "Access denied.",

            _ => "An unexpected application error occurred."
        };
    }
}