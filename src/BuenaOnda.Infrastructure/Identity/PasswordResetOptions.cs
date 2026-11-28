namespace BuenaOnda.Infrastructure.Identity;

/// <summary>
/// Claves de recuperación de contraseña dentro de la sección <c>Auth</c>.
/// </summary>
internal sealed class PasswordResetOptions
{
    public const string SectionName = "Auth";

    public string PasswordResetUrl { get; set; } = string.Empty;

    public bool HasValidUrl() =>
        Uri.TryCreate(PasswordResetUrl, UriKind.Absolute, out var url)
        && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps);
}
