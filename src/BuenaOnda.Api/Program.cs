using BuenaOnda.Api;
using BuenaOnda.Api.Common;
using BuenaOnda.Application;
using BuenaOnda.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// No se anuncia qué servidor atiende.
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddApi();

var app = builder.Build();

// El orden importa. Primero la IP y el esquema reales, que usa todo lo que sigue.
app.UseForwardedHeaders();
// Los errores se registran dentro del ámbito de correlación.
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
// Los errores sin cuerpo (ruta inexistente, método no permitido, etc.) se completan siempre como
// ProblemDetails, aunque el cliente no pida JSON.
app.UseStatusCodePages(context => TypedResults
    .Problem(ApiProblems.Create(context.HttpContext.Response.StatusCode))
    .ExecuteAsync(context.HttpContext));
// Antes del límite: las respuestas 429 también necesitan las cabeceras CORS.
app.UseCors();
// Se limita antes de autenticar, para frenar el abuso con el menor trabajo posible.
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapApiDocumentation();
app.MapEndpoints();

app.Run();
