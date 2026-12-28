using System.Text.Json;
using BookNPlay.API.Middlewares;
using BookNPlay.Application.Common.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace BookNPlay.IntegrationTests.Middlewares;

public class GlobalExceptionMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WhenNotFoundExceptionThrown_Returns404ProblemDetails()
    {
        var context = CreateContext();
        var middleware = CreateMiddleware(_ => throw new NotFoundException("Arena not found."));

        await middleware.InvokeAsync(context);

        var body = await ReadBodyAsync(context);
        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        Assert.Equal(404, body.GetProperty("status").GetInt32());
        Assert.Equal("Not found", body.GetProperty("title").GetString());
        Assert.Equal("Arena not found.", body.GetProperty("detail").GetString());
        Assert.True(body.TryGetProperty("traceId", out _));
        Assert.True(context.Response.Headers.ContainsKey("X-Correlation-ID"));
    }

    [Fact]
    public async Task InvokeAsync_WhenForbiddenExceptionThrown_Returns403ProblemDetails()
    {
        var context = CreateContext();
        var middleware = CreateMiddleware(_ => throw new ForbiddenException("No permission."));

        await middleware.InvokeAsync(context);

        var body = await ReadBodyAsync(context);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.Equal(403, body.GetProperty("status").GetInt32());
        Assert.Equal("Forbidden", body.GetProperty("title").GetString());
    }

    [Fact]
    public async Task InvokeAsync_WhenConflictExceptionThrown_Returns409ProblemDetails()
    {
        var context = CreateContext();
        var middleware = CreateMiddleware(_ => throw new ConflictException("Handler already assigned."));

        await middleware.InvokeAsync(context);

        var body = await ReadBodyAsync(context);
        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
        Assert.Equal(409, body.GetProperty("status").GetInt32());
        Assert.Equal("Conflict", body.GetProperty("title").GetString());
    }

    [Fact]
    public async Task InvokeAsync_WhenValidationExceptionThrown_Returns400ProblemDetails()
    {
        var context = CreateContext();
        var errors = new Dictionary<string, string[]>
        {
            ["arenaId"] = ["Arena ID is required."]
        };
        var middleware = CreateMiddleware(_ => throw new ValidationException("Validation failed.", errors));

        await middleware.InvokeAsync(context);

        var body = await ReadBodyAsync(context);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        Assert.Equal("Validation failed", body.GetProperty("title").GetString());
        Assert.Equal("Arena ID is required.", body.GetProperty("errors").GetProperty("arenaId")[0].GetString());
        Assert.True(body.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task InvokeAsync_WhenUnhandledExceptionThrown_Returns500SafeProblemDetails()
    {
        var context = CreateContext();
        var middleware = CreateMiddleware(_ => throw new InvalidOperationException("sensitive db failure"));

        await middleware.InvokeAsync(context);

        var body = await ReadBodyAsync(context);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal(500, body.GetProperty("status").GetInt32());
        Assert.Equal("Internal server error", body.GetProperty("title").GetString());
        Assert.Equal("An unexpected error occurred.", body.GetProperty("detail").GetString());
        Assert.DoesNotContain("sensitive db failure", body.ToString());
    }

    [Fact]
    public async Task InvokeAsync_WhenCorrelationIdProvided_UsesSameCorrelationId()
    {
        var context = CreateContext();
        context.Request.Headers["X-Correlation-ID"] = "test-correlation-id";
        var middleware = CreateMiddleware(_ => throw new NotFoundException("Missing."));

        await middleware.InvokeAsync(context);

        var body = await ReadBodyAsync(context);
        Assert.Equal("test-correlation-id", context.Response.Headers["X-Correlation-ID"].ToString());
        Assert.Equal("test-correlation-id", body.GetProperty("traceId").GetString());
    }

    private static DefaultHttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/test";
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static GlobalExceptionMiddleware CreateMiddleware(RequestDelegate next)
    {
        return new GlobalExceptionMiddleware(
            next,
            NullLogger<GlobalExceptionMiddleware>.Instance,
            new TestHostEnvironment());
    }

    private static async Task<JsonElement> ReadBodyAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(context.Response.Body);
        return document.RootElement.Clone();
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "BookNPlay.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = default!;
    }
}
