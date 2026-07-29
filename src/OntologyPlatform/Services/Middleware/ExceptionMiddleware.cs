using System.Net;
using System.Text.Json;
using Serilog;

namespace OntologyPlatform.Services.Middleware;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IDiagnosticContext _diagnosticContext;

    public ExceptionMiddleware(RequestDelegate next, IDiagnosticContext diagnosticContext)
    {
        _next = next;
        _diagnosticContext = diagnosticContext;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ArgumentException ex)
        {
            _diagnosticContext.Set("ExceptionType", "ValidationError");
            Log.Warning(ex, "Validation error on {Path}: {Message}", context.Request.Path, ex.Message);
            await WriteProblemDetailsAsync(context, HttpStatusCode.BadRequest, "Validation Error", ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            _diagnosticContext.Set("ExceptionType", "NotFound");
            Log.Warning(ex, "Resource not found on {Path}: {Message}", context.Request.Path, ex.Message);
            await WriteProblemDetailsAsync(context, HttpStatusCode.NotFound, "Not Found", ex.Message);
        }
        catch (Exception ex)
        {
            _diagnosticContext.Set("ExceptionType", "InternalError");
            Log.Error(ex, "Unhandled exception on {Path}: {Message}", context.Request.Path, ex.Message);
            await WriteProblemDetailsAsync(context, HttpStatusCode.InternalServerError, "Internal Server Error", "An unexpected error occurred");
        }
    }

    private static async Task WriteProblemDetailsAsync(HttpContext context, HttpStatusCode statusCode, string title, string detail)
    {
        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = (int)statusCode;

        var problem = new
        {
            type = $"https://httpstatuses.com/{(int)statusCode}",
            title,
            status = (int)statusCode,
            detail,
            instance = context.Request.Path
        };

        await JsonSerializer.SerializeAsync(context.Response.Body, problem, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        });
    }
}
