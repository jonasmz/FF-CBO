using System.Text.RegularExpressions;

namespace BuenaOnda.Api.Common;

/// <summary>
/// Asigna a cada solicitud un identificador de correlación, lo agrega a todos sus logs y lo devuelve
/// en la cabecera <c>X-Correlation-ID</c>. Respeta el que envíe el cliente si tiene un formato seguro.
/// </summary>
internal sealed partial class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    private const string HeaderName = "X-Correlation-ID";

    private static readonly object ItemKey = new();

    public static string? GetCorrelationId(HttpContext context) => context.Items[ItemKey] as string;

    public async Task InvokeAsync(HttpContext context)
    {
        var requested = context.Request.Headers[HeaderName].ToString();
        var correlationId = ValidId().IsMatch(requested) ? requested : Guid.NewGuid().ToString("N");

        context.Items[ItemKey] = correlationId;

        // Se agrega al enviar la respuesta porque el manejo de errores limpia las cabeceras.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (logger.BeginScope("CorrelationId: {CorrelationId}", correlationId))
        {
            await next(context);
        }
    }

    [GeneratedRegex(@"^[A-Za-z0-9._-]{1,64}\z")]
    private static partial Regex ValidId();
}
