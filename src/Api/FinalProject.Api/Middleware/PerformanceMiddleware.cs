using System.Diagnostics;

namespace FinalProject.Api.Middleware;

public class PerformanceMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<PerformanceMiddleware> _logger;

    public PerformanceMiddleware(RequestDelegate next, ILogger<PerformanceMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        var path = context.Request.Path;
        var method = context.Request.Method;

        await _next(context);

        sw.Stop();

        var elapsed = sw.ElapsedMilliseconds;
        var statusCode = context.Response.StatusCode;

        if (elapsed > 1000)
            _logger.LogWarning(
                "Slow request: {Method} {Path} responded {StatusCode} in {Elapsed}ms",
                method, path, statusCode, elapsed);
        else if (elapsed > 500)
            _logger.LogInformation(
                "Request: {Method} {Path} responded {StatusCode} in {Elapsed}ms",
                method, path, statusCode, elapsed);
        else
            _logger.LogDebug(
                "Request: {Method} {Path} responded {StatusCode} in {Elapsed}ms",
                method, path, statusCode, elapsed);

        if (!context.Response.HasStarted)
            context.Response.Headers["X-Response-Time-Ms"] = elapsed.ToString();
    }
}