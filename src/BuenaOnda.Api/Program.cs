using BuenaOnda.Api;
using BuenaOnda.Api.Common;
using BuenaOnda.Application;
using BuenaOnda.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddApi();

var app = builder.Build();

// El orden importa: los errores se registran dentro del ámbito de correlación.
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
// Los errores sin cuerpo (ruta inexistente, método no permitido, etc.) se completan siempre como
// ProblemDetails, aunque el cliente no pida JSON.
app.UseStatusCodePages(context => TypedResults
    .Problem(ApiProblems.Create(context.HttpContext.Response.StatusCode))
    .ExecuteAsync(context.HttpContext));
// Se limita antes de autenticar, para frenar el abuso con el menor trabajo posible.
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapApiDocumentation();
app.MapEndpoints();

app.Run();
