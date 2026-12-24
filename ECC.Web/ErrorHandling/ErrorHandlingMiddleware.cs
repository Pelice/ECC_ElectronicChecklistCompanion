using System.Text.Json;

namespace ECC.Web.ErrorHandling
{
    /// <summary>
    /// Global exception middleware: catches unhandled exceptions,
    /// tracks them in ErrorTracker and redirects to the error page.
    /// </summary>
    public class ErrorHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ErrorHandlingMiddleware> _logger;

        public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, ErrorTracker tracker, IWebHostEnvironment env)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception on {Path}", context.Request.Path);

                var details = BuildErrorDetails(context, ex, env);
                tracker.Track(details);

                if (!context.Response.HasStarted)
                {
                    context.Response.Clear();
                    context.Response.Redirect($"/error/{details.ErrorId}");
                }
            }
        }

        private static ErrorDetails BuildErrorDetails(HttpContext context, Exception ex, IWebHostEnvironment env)
        {
            var inner = ex.InnerException;

            string? dataJson = null;
            if (ex.Data.Count > 0)
            {
                try
                {
                    var data = ex.Data.Keys.Cast<object>()
                        .ToDictionary(k => k.ToString() ?? "?", k => ex.Data[k]?.ToString());
                    dataJson = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
                }
                catch { /* ignore serialization errors */ }
            }

            return new ErrorDetails
            {
                ExceptionType = ex.GetType().FullName ?? ex.GetType().Name,
                Message = ex.Message,
                StackTrace = ex.StackTrace ?? "(no stack trace available)",
                InnerExceptionType = inner?.GetType().FullName,
                InnerExceptionMessage = inner?.Message,
                InnerExceptionStackTrace = inner?.StackTrace,
                RequestPath = context.Request.Path.Value ?? "/",
                RequestMethod = context.Request.Method,
                UserAgent = context.Request.Headers.UserAgent.ToString(),
                EnvironmentName = env.EnvironmentName,
                DotNetVersion = Environment.Version.ToString(),
                OSVersion = Environment.OSVersion.ToString(),
                MachineName = Environment.MachineName,
                ExceptionDataJson = dataJson
            };
        }
    }

    public static class ErrorHandlingMiddlewareExtensions
    {
        public static IApplicationBuilder UseCentralizedErrorHandling(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<ErrorHandlingMiddleware>();
        }
    }
}
