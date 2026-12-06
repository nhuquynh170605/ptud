namespace QTKD.Api.Exceptions;

public class BusinessRuleException(string message, string? errorCode = null) : Exception(message)
{
    public string? ErrorCode { get; } = errorCode;
}
