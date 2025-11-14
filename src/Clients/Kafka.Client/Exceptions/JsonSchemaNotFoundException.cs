namespace Kafka.Client.Exceptions;

public class JsonSchemaNotFoundException: Exception
{
    public JsonSchemaNotFoundException(string message, Exception innerException) : base(message, innerException)
    {
    }
    
    public JsonSchemaNotFoundException(string message) : base(message)
    {
    }
}