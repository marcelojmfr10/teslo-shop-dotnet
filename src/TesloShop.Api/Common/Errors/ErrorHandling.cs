using System.Text.Json;

namespace TesloShop.Api.Common.Errors;

public static class ErrorHandling
{
    public static async Task WriteAsync(HttpContext ctx, HttpError error)
    {
        ctx.Response.StatusCode = error.Status;
        await ctx.Response.WriteAsJsonAsync(error.ToBody());
    }

    /// <summary>Convierte HttpError en JSON de Nest, y cualquier otra excepción en 500.</summary>
    public static IApplicationBuilder UseHttpErrors(this IApplicationBuilder app) => app.Use(async (ctx, next) =>
    {
        try
        {
            await next();
        }
        catch (HttpError e) when (!ctx.Response.HasStarted)
        {
            await WriteAsync(ctx, e);
        }
        catch (BadHttpRequestException e) when (!ctx.Response.HasStarted)
        {
            await WriteAsync(ctx, HttpError.BadRequest(e.Message));
        }
        catch (Exception e) when (!ctx.Response.HasStarted)
        {
            ctx.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Errors").LogError(e, "Unhandled");
            ctx.Response.StatusCode = 500;
            await ctx.Response.WriteAsJsonAsync(new Dictionary<string, object?>
            {
                ["message"] = "Internal server error",
                ["statusCode"] = 500,
            });
        }
    });

    /// <summary>Rutas inexistentes: igual que Nest ("Cannot GET /api/x").</summary>
    public static void MapNotFound(this IEndpointRouteBuilder app) =>
        app.MapFallback(ctx => WriteAsync(ctx, HttpError.NotFound($"Cannot {ctx.Request.Method} {ctx.Request.Path}")));

    public static async Task<JsonDocument?> TryParse(Stream s)
    {
        try { return await JsonDocument.ParseAsync(s); }
        catch (JsonException) { return null; }
    }
}
