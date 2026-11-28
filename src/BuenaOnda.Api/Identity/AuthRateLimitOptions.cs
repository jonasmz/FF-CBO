namespace BuenaOnda.Api.Identity;

/// <summary>
/// Solicitudes que cada dirección IP puede hacer a <c>/auth</c> por intervalo (sección
/// <c>Auth:RateLimit</c>).
/// </summary>
internal sealed class AuthRateLimitOptions
{
    public const string SectionName = "Auth:RateLimit";
    public const string PolicyName = "auth";

    public int PermitLimit { get; set; } = 20;

    public int WindowSeconds { get; set; } = 60;
}
