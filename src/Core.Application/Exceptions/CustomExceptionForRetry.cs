namespace Core.Application.Exceptions;

public class CustomExceptionForRetry(string message) : Exception(message)
{
    
}