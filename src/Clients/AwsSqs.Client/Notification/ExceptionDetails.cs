namespace AwsSqs.Client.Notification;

public class ExceptionDetails
{
    /// <summary>
    /// The type of exception that occurred.(e.g., AuthorizationException, TransportException DataException)
    /// </summary>
    public required string Type { get; set; }

    /// <summary>
    /// The message associated with the exception.
    /// </summary>
    public required string Message { get; set; }

    /// <summary>
    /// The stack trace of the exception, providing details about where the exception occurred in the code.
    /// </summary>
    public required Exception InnerException { get; set; } // Inner exception (if exists)
}