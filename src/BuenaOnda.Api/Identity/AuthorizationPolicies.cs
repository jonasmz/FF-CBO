namespace BuenaOnda.Api.Identity;

/// <summary>
/// Políticas por rol. Lo que puede hacer cualquier rol solo exige autenticación.
/// </summary>
internal static class AuthorizationPolicies
{
    public const string AdminOnly = "AdminOnly";
}
