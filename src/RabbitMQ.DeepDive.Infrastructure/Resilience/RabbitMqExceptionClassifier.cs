using RabbitMQ.Client.Exceptions;
using System.Net.Sockets;
using System.Security.Authentication;

namespace RabbitMQ.DeepDive.Infrastructure.Resilience;

public static class RabbitMqExceptionClassifier
{
    public static bool IsTransient(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception switch
        {
            OperationCanceledException => false,

            PossibleAuthenticationFailureException => false,

            AuthenticationException => false,

            UnauthorizedAccessException => false,

            ArgumentException => false,

            TimeoutException => true,

            SocketException socketException => IsTransientSocketError(socketException.SocketErrorCode),

            AggregateException aggregateException => aggregateException.InnerExceptions.Count > 0 && aggregateException.InnerExceptions.All(IsTransient),

            BrokerUnreachableException { InnerException: { } inner } => IsTransient(inner),

            ConnectFailureException { InnerException: { } inner } => IsTransient(inner),

            _ => false
        };
    }

    private static bool IsTransientSocketError(SocketError socketError)
    {
        return socketError switch
        {
            SocketError.ConnectionRefused => true,
            SocketError.ConnectionReset => true,
            SocketError.ConnectionAborted => true,
            SocketError.NetworkDown => true,
            SocketError.NetworkUnreachable => true,
            SocketError.HostUnreachable => true,
            SocketError.TimedOut => true,
            SocketError.TryAgain => true,

            _ => false
        };
    }
    public static string GetErrorReason(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var rootException = exception.GetBaseException();

        return rootException switch
        {
            SocketException socketException => socketException.SocketErrorCode.ToString(),

            TimeoutException => nameof(TimeoutException),

            AuthenticationFailureException => nameof(AuthenticationFailureException),

            OperationCanceledException => nameof(OperationCanceledException),

            _ => rootException.GetType().Name
        };
    }
}