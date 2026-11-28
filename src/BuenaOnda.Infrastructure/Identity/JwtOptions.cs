using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace BuenaOnda.Infrastructure.Identity;

/// <summary>
/// Configuración de la sección <c>Jwt</c>, común a la emisión y a la validación.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>HMAC-SHA256 necesita una clave de al menos 256 bits.</summary>
    internal const int MinSigningKeyBytes = 32;

    public const string Algorithm = SecurityAlgorithms.HmacSha256;

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 15;

    public int RefreshTokenDays { get; set; } = 7;

    public SymmetricSecurityKey CreateSecurityKey() => new(Encoding.UTF8.GetBytes(SigningKey));

    internal bool HasStrongSigningKey() => Encoding.UTF8.GetByteCount(SigningKey) >= MinSigningKeyBytes;
}
