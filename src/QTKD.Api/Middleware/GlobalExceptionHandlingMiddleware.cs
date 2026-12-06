using Microsoft.AspNetCore.Mvc;
using QTKD.Api.Exceptions;

namespace QTKD.Api.Middleware;

public class GlobalExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception occurred while processing request {Path}", context.Request.Path);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        (int statusCode, string title, string? errorCode) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Not Found", null),
            ConflictException conflictEx => (StatusCodes.Status409Conflict, "Conflict", conflictEx.ErrorCode),
            BusinessRuleException ruleEx => (StatusCodes.Status400BadRequest, "Business Rule Violation", ruleEx.ErrorCode),
            ArgumentException => (StatusCodes.Status400BadRequest, "Bad Request", null),
            _ => (StatusCodes.Status500InternalServerError, "Internal Server Error", null)
        };

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = statusCode == StatusCodes.Status500InternalServerError
                ? "An unexpected error occurred."
                : exception.Message,
            Instance = context.Request.Path
        };

        if (!string.IsNullOrWhiteSpace(errorCode))
        {
            problemDetails.Extensions["errorCode"] = errorCode;
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";
        return context.Response.WriteAsJsonAsync(problemDetails);
    }
}
