using Microsoft.AspNetCore.Identity;

namespace BuenaOnda.Infrastructure.Identity;

internal static class IdentityResultExtensions
{
    /// <summary>Convierte en excepción un fallo de Identity que no se espera.</summary>
    public static void EnsureSucceeded(this IdentityResult result, string action)
    {
        if (!result.Succeeded)
        {
            // Solo los códigos: las descripciones pueden repetir datos recibidos.
            var codes = string.Join(", ", result.Errors.Select(error => error.Code));
            throw new InvalidOperationException($"No se pudo {action}: {codes}.");
        }
    }
}
