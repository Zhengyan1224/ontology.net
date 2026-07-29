using System.Text.Json;
using Microsoft.AspNetCore.Http;
using NSubstitute;
using OntologyPlatform.Services.Middleware;
using Serilog;
using Xunit;

namespace OntologyPlatform.Tests;

public class ExceptionMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_KeyNotFoundException_Returns404()
    {
        var diagnosticContext = Substitute.For<IDiagnosticContext>();
        var middleware = new ExceptionMiddleware(ctx => throw new KeyNotFoundException("not found"), diagnosticContext);

        var ctx = new DefaultHttpContext();
        ctx.Request.Path = "/api/test";
        var stream = new MemoryStream();
        ctx.Response.Body = stream;

        await middleware.InvokeAsync(ctx);

        Assert.Equal(404, ctx.Response.StatusCode);
        stream.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(stream).ReadToEndAsync();
        Assert.Contains("Not Found", body);
        Assert.Contains("not found", body);
    }

    [Fact]
    public async Task InvokeAsync_ArgumentException_Returns400()
    {
        var diagnosticContext = Substitute.For<IDiagnosticContext>();
        var middleware = new ExceptionMiddleware(ctx => throw new ArgumentException("invalid"), diagnosticContext);

        var ctx = new DefaultHttpContext();
        ctx.Request.Path = "/api/test";
        var stream = new MemoryStream();
        ctx.Response.Body = stream;

        await middleware.InvokeAsync(ctx);

        Assert.Equal(400, ctx.Response.StatusCode);
        stream.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(stream).ReadToEndAsync();
        Assert.Contains("Validation Error", body);
    }

    [Fact]
    public async Task InvokeAsync_GenericException_Returns500()
    {
        var diagnosticContext = Substitute.For<IDiagnosticContext>();
        var middleware = new ExceptionMiddleware(ctx => throw new Exception("unexpected"), diagnosticContext);

        var ctx = new DefaultHttpContext();
        ctx.Request.Path = "/api/test";
        var stream = new MemoryStream();
        ctx.Response.Body = stream;

        await middleware.InvokeAsync(ctx);

        Assert.Equal(500, ctx.Response.StatusCode);
        stream.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(stream).ReadToEndAsync();
        Assert.Contains("Internal Server Error", body);
    }

    [Fact]
    public async Task InvokeAsync_NoException_PassesThrough()
    {
        var diagnosticContext = Substitute.For<IDiagnosticContext>();
        var middleware = new ExceptionMiddleware(ctx => Task.CompletedTask, diagnosticContext);

        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(ctx);

        Assert.Equal(200, ctx.Response.StatusCode);
    }
}
