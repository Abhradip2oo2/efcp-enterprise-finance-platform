using EFCP.FinanceInvoice.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EFCP.FinanceInvoice.API.Middleware;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is ValidationException validationEx)
        {
            var errors = validationEx.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            await httpContext.Response.WriteAsJsonAsync(new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Instance = httpContext.Request.Path
            }, cancellationToken);
            return true;
        }

        var (status, title, detail) = exception switch
        {
            DomainException domainEx when domainEx.Code.Contains("exists", StringComparison.OrdinalIgnoreCase)
                                       || domainEx.Code.Contains("duplicate", StringComparison.OrdinalIgnoreCase)
                => (StatusCodes.Status409Conflict, "Conflict", domainEx.Message),
            DomainException domainEx
                => (StatusCodes.Status422UnprocessableEntity, domainEx.Code, domainEx.Message),
            UnauthorizedAccessException unauthorizedEx
                => (StatusCodes.Status401Unauthorized, "Unauthorized", unauthorizedEx.Message),
            KeyNotFoundException notFoundEx
                => (StatusCodes.Status404NotFound, "Not Found", notFoundEx.Message),
            DbUpdateConcurrencyException
                => (StatusCodes.Status409Conflict, "Concurrency Conflict", "The record was modified by another request. Please reload and retry."),
            _ => (StatusCodes.Status500InternalServerError, "Server Error", "An unexpected error occurred.")
        };

        if (status >= 500)
            _logger.LogError(exception, "Unhandled exception while processing {Path}", httpContext.Request.Path);
        else
            _logger.LogWarning("Request failed with {Status} at {Path}: {Message}", status, httpContext.Request.Path, exception.Message);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };
        problem.Extensions["correlationId"] = httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
