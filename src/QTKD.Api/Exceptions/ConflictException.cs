namespace QTKD.Api.Exceptions;

public class ConflictException(string message, string? errorCode = null) : Exception(message)
{
    public string? ErrorCode { get; } = errorCode;
}
