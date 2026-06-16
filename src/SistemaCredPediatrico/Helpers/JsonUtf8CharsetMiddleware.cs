namespace SistemaCredPediatrico.Helpers;

/// <summary>Asegura charset=utf-8 en respuestas JSON de la API.</summary>
public sealed class JsonUtf8CharsetMiddleware
{
    private readonly RequestDelegate _next;

    public JsonUtf8CharsetMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var ct = context.Response.ContentType;
            if (ct != null
                && ct.StartsWith("application/json", StringComparison.OrdinalIgnoreCase)
                && !ct.Contains("charset=", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.ContentType = ct + "; charset=utf-8";
            }

            return Task.CompletedTask;
        });

        await _next(context);
    }
}
