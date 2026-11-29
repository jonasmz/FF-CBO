using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BuenaOnda.Infrastructure.Identity;

/// <summary>
/// Cifrado de las claves de protección de datos con un certificado (sección <c>DataProtection</c>).
/// </summary>
internal static class KeyProtection
{
    private const string PathKey = "DataProtection:CertificatePath";
    private const string PasswordKey = "DataProtection:CertificatePassword";

    public static IDataProtectionBuilder ProtectKeysWithConfiguredCertificate(
        this IDataProtectionBuilder builder,
        IConfiguration configuration)
    {
        var path = configuration[PathKey];

        // En producción las claves no pueden quedar en claro en la base. Se comprueba al arrancar el host,
        // no al registrar, para que dotnet ef pueda construir el modelo sin certificado.
        builder.Services.AddOptions<KeyProtectionState>()
            .Validate<IHostEnvironment>(
                (_, environment) => !environment.IsProduction() || !string.IsNullOrWhiteSpace(path),
                $"En producción es obligatorio '{PathKey}': las claves de protección de datos se guardan "
                + "cifradas.")
            .ValidateOnStart();

        return string.IsNullOrWhiteSpace(path)
            ? builder
            : builder.ProtectKeysWithCertificate(Load(path, configuration[PasswordKey]));
    }

    private static X509Certificate2 Load(string path, string? password)
    {
        try
        {
            var certificate = X509CertificateLoader.LoadPkcs12FromFile(path, password);

            return certificate.HasPrivateKey
                ? certificate
                : throw new InvalidOperationException($"El certificado de '{PathKey}' no tiene clave privada.");
        }
        catch (Exception exception) when (exception is CryptographicException or IOException
            or UnauthorizedAccessException)
        {
            throw new InvalidOperationException(
                $"No se pudo abrir el certificado de '{PathKey}'. Revisar que el archivo PKCS#12 exista, se "
                + $"pueda leer y que '{PasswordKey}' sea correcta.",
                exception);
        }
    }

    // Solo sirve para validar la configuración al arrancar.
    private sealed class KeyProtectionState;
}
