using System.Text.Json;
using BookNPlay.Application.Common.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace BookNPlay.API.Middlewares;

public sealed class GlobalExceptionMiddleware
{
    private const string CorrelationIdHeader = "X-Correlation-ID";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = GetOrCreateCorrelationId(context);
        context.Response.Headers[CorrelationIdHeader] = correlationId;
        context.Items[CorrelationIdHeader] = correlationId;

        try
        {
            await _next(context);
        }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            await HandleExceptionAsync(context, exception, correlationId);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception, string correlationId)
    {
        var (statusCode, title, detail, errors) = MapException(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception,
                "Unhandled exception. TraceId: {TraceId}, Path: {Path}",
                correlationId, context.Request.Path);
        }
        else
        {
            _logger.LogWarning(exception,
                "Request failed. TraceId: {TraceId}, StatusCode: {StatusCode}, Path: {Path}",
                correlationId, statusCode, context.Request.Path);
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";
        context.Response.Headers[CorrelationIdHeader] = correlationId;

        ProblemDetails problemDetails = errors is null
            ? new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = context.Request.Path
            }
            : new ValidationProblemDetails(errors)
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = context.Request.Path
            };

        problemDetails.Extensions["traceId"] = correlationId;

        await context.Response.WriteAsync(JsonSerializer.Serialize(problemDetails, problemDetails.GetType(), JsonOptions));
    }

    private (int StatusCode, string Title, string Detail, IDictionary<string, string[]>? Errors) MapException(
        Exception exception)
    {
        return exception switch
        {
            ValidationException validationException => (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                validationException.Message,
                validationException.Errors.Count > 0 ? validationException.Errors : null),

            FluentValidation.ValidationException fluentValidationException => (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                "One or more validation errors occurred.",
                fluentValidationException.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),

            BadHttpRequestException badHttpRequestException => (
                StatusCodes.Status400BadRequest,
                "Bad request",
                badHttpRequestException.Message,
                null),

            NotFoundException notFoundException => (
                StatusCodes.Status404NotFound,
                "Not found",
                notFoundException.Message,
                null),

            ForbiddenException forbiddenException => (
                StatusCodes.Status403Forbidden,
                "Forbidden",
                forbiddenException.Message,
                null),

            ConflictException conflictException => (
                StatusCodes.Status409Conflict,
                "Conflict",
                conflictException.Message,
                null),

            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                "Authentication is required or the token is invalid.",
                null),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal server error",
                _environment.IsDevelopment() ? exception.Message : "An unexpected error occurred.",
                null)
        };
    }

    private static string GetOrCreateCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(CorrelationIdHeader, out var values))
        {
            var correlationId = values.ToString().Trim();
            if (!string.IsNullOrWhiteSpace(correlationId))
            {
                return correlationId;
            }
        }

        return context.TraceIdentifier;
    }
}
