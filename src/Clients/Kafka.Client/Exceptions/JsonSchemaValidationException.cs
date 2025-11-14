namespace Kafka.Client.Exceptions;

public class JsonSchemaValidationException(string message) : Exception(message)
{
}