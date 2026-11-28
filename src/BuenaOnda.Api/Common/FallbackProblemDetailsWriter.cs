namespace BuenaOnda.Api.Common;

/// <summary>
/// Escribe los errores cuando el cliente no acepta JSON, para que conserven la misma forma. Se usa solo
/// si el escritor por defecto no puede responder, por eso se registra después de él.
/// </summary>
internal sealed class FallbackProblemDetailsWriter : IProblemDetailsWriter
{
    public bool CanWrite(ProblemDetailsContext context) => true;

    public ValueTask WriteAsync(ProblemDetailsContext context)
    {
        ApiProblems.Customize(context);

        // Se serializa como object para incluir las propiedades del tipo concreto (errores de validación).
        return new ValueTask(context.HttpContext.Response.WriteAsJsonAsync<object>(
            context.ProblemDetails,
            options: null,
            contentType: "application/problem+json",
            context.HttpContext.RequestAborted));
    }
}
