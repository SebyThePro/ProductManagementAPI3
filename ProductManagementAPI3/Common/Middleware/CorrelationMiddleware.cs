namespace Product_Management_API3.Common.Middleware;

/// Middleware to add a correlation ID to the request/response pipeline
/// and the logging scope.
public class CorrelationMiddleware
{
    private const string CorrelationIdHeaderName = "X-Correlation-ID";
    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationMiddleware> _logger;

    public CorrelationMiddleware(RequestDelegate next, ILogger<CorrelationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // 1. Try to get the Correlation ID from the incoming request header
        if (!context.Request.Headers.TryGetValue(CorrelationIdHeaderName, out var correlationId))
        {
            // 2. If it doesn't exist, create a new one
            correlationId = Guid.NewGuid().ToString("N");
        }

        // 3. Add the Correlation ID to the response header
        context.Response.OnStarting(() =>
        {
            if (!context.Response.Headers.ContainsKey(CorrelationIdHeaderName))
            {
                context.Response.Headers.Add(CorrelationIdHeaderName, correlationId);
            }
            return Task.CompletedTask;
        });

        // 4. Add the Correlation ID to the logging scope
        // This is the most important part for logging.
        using (_logger.BeginScope("CorrelationId: {CorrelationId}", (string?)correlationId))
        {
            await _next(context);
        }
    }
}

// Extension method to make it easy to register in Program.cs
public static class CorrelationMiddlewareExtensions
{
    public static IApplicationBuilder UseCorrelationMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<CorrelationMiddleware>();
    }
}