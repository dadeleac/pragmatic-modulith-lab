using System.Diagnostics;

namespace Academy.Api;

public sealed partial class RequestLoggingMiddleware(
    RequestDelegate next,
    ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var startedAt = Stopwatch.GetTimestamp();

        try
        {
            await next(context);

            var elapsed = Stopwatch.GetElapsedTime(startedAt);
            var traceId = Activity.Current?.TraceId.ToString()
                ?? context.TraceIdentifier;

            LogRequestCompleted(
                logger,
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                elapsed.TotalMilliseconds,
                traceId);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            var elapsed = Stopwatch.GetElapsedTime(startedAt);
            var traceId = Activity.Current?.TraceId.ToString()
                ?? context.TraceIdentifier;

            LogRequestCancelled(
                logger,
                context.Request.Method,
                context.Request.Path,
                elapsed.TotalMilliseconds,
                traceId);
            throw;
        }
    }

    [LoggerMessage(
        EventId = 1000,
        Level = LogLevel.Information,
        Message = "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMilliseconds:F1} ms; TraceId={TraceId}")]
    private static partial void LogRequestCompleted(
        ILogger logger,
        string method,
        PathString path,
        int statusCode,
        double elapsedMilliseconds,
        string traceId);

    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "HTTP {Method} {Path} was cancelled after {ElapsedMilliseconds:F1} ms; TraceId={TraceId}")]
    private static partial void LogRequestCancelled(
        ILogger logger,
        string method,
        PathString path,
        double elapsedMilliseconds,
        string traceId);
}
