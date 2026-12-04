using System.Net;
using BuenaOnda.PrintAgent;
using BuenaOnda.PrintAgent.Printers;
using Microsoft.AspNetCore.Http.HttpResults;

// La configuración se lee junto al ejecutable, aunque se inicie desde otra carpeta.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});

var options = builder.Configuration.GetSection(AgentOptions.Section).Get<AgentOptions>() ?? new AgentOptions();
var allowedOrigins = options.AllowedOrigins
    .Select(origin => origin.Trim().TrimEnd('/'))
    .ToHashSet(StringComparer.OrdinalIgnoreCase);

// Solo en la propia PC: no es accesible desde la red.
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.Listen(IPAddress.Loopback, options.Port);
    kestrel.Limits.MaxRequestBodySize = options.MaxJobBytes;
});

// Como servicio de Windows o de systemd, según cómo se inicie; ejecutado a mano, no cambia nada.
builder.Services.AddWindowsService(service => service.ServiceName = "BuenaOndaPrintAgent");
builder.Services.AddSystemd();

builder.Services.AddSingleton<IRawPrinter>(services =>
{
    IRawPrinter system = OperatingSystem.IsWindows()
        ? ActivatorUtilities.CreateInstance<WindowsPrinter>(services)
        : ActivatorUtilities.CreateInstance<CupsPrinter>(services);

    return string.IsNullOrWhiteSpace(options.DumpDirectory) ? system : new FilePrinter(system, options.DumpDirectory);
});

var app = builder.Build();

// Un navegador siempre envía Origin en estos pedidos: solo se aceptan los de la aplicación. Sin Origin, el pedido
// viene de un programa de la misma PC, que igual podría usar la impresora.
app.Use(async (context, next) =>
{
    var origin = context.Request.Headers.Origin.ToString();

    if (origin.Length > 0)
    {
        if (!allowedOrigins.Contains(origin.TrimEnd('/')))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new ErrorResponse("Origen no permitido."));
            return;
        }

        context.Response.Headers.AccessControlAllowOrigin = origin;
        context.Response.Headers.Vary = "Origin";
    }

    if (HttpMethods.IsOptions(context.Request.Method))
    {
        context.Response.Headers.AccessControlAllowMethods = "GET, POST";
        context.Response.Headers.AccessControlAllowHeaders = "Content-Type";
        context.Response.Headers.AccessControlMaxAge = "600";

        // Comprobación previa de Chrome para acceder a la red local desde un sitio público.
        if (context.Request.Headers.ContainsKey("Access-Control-Request-Private-Network"))
        {
            context.Response.Headers["Access-Control-Allow-Private-Network"] = "true";
        }

        context.Response.StatusCode = StatusCodes.Status204NoContent;
        return;
    }

    await next(context);
});

app.MapGet("/printers", async (IRawPrinter printers, CancellationToken cancellationToken) =>
    TypedResults.Ok(new PrintersResponse(
        typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "0.0.0",
        await printers.ListAsync(cancellationToken))));

app.MapPost("/print", async Task<Results<NoContent, BadRequest<ErrorResponse>, NotFound<ErrorResponse>, JsonHttpResult<ErrorResponse>>> (
    string? printer,
    HttpRequest request,
    IRawPrinter printers,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(printer))
    {
        return TypedResults.BadRequest(new ErrorResponse("Indique la impresora."));
    }

    using var body = new MemoryStream();
    await request.Body.CopyToAsync(body, cancellationToken);

    if (body.Length == 0)
    {
        return TypedResults.BadRequest(new ErrorResponse("El trabajo está vacío."));
    }

    if (!(await printers.ListAsync(cancellationToken)).Contains(printer))
    {
        return TypedResults.NotFound(new ErrorResponse($"No existe la impresora {printer} en esta PC."));
    }

    try
    {
        await printers.PrintAsync(printer, body.ToArray(), cancellationToken);
        return TypedResults.NoContent();
    }
    catch (PrintException exception)
    {
        return TypedResults.Json(new ErrorResponse(exception.Message), statusCode: StatusCodes.Status502BadGateway);
    }
});

app.Run();

internal sealed record PrintersResponse(string Version, IReadOnlyList<string> Printers);

internal sealed record ErrorResponse(string Message);
