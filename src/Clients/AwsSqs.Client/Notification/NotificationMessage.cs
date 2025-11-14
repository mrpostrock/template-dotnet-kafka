namespace AwsSqs.Client.Notification;

public class NotificationMessage(long offset, string? messageId, string originalPayload, ExceptionDetails exception)
{
    /// <summary>
    /// Offset of the message
    /// </summary>
    public long Offset { get; set; } = offset;
    
    /// <summary>
    /// Message id from the original message
    /// </summary>
    public string? MessageId { get; set; } = messageId;
    
    /// <summary>
    /// Original payload in string representation
    /// </summary>
    public string OriginalPayload { get; set; } =  originalPayload;

    /// <summary>
    /// The exception details if an error occurred during processing.
    /// </summary>
    public ExceptionDetails Exception { get; set; } = exception;
}
