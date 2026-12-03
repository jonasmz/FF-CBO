using BuenaOnda.Application.Audit;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Eventos de auditoría del módulo de identidad.
/// </summary>
public static class IdentityAudit
{
    public const string UserEntity = "user";
    public const string RoleEntity = "role";

    public const string LoggedIn = "identity.logged_in";
    public const string LoginFailed = "identity.login_failed";
    public const string LoggedOut = "identity.logged_out";
    public const string SessionRefreshed = "identity.session_refreshed";
    public const string SessionRevoked = "identity.session_revoked";
    public const string RefreshTokenReused = "identity.refresh_token_reused";
    public const string AccountLocked = "identity.account_locked";
    public const string PasswordChanged = "identity.password_changed";
    public const string PasswordChangeFailed = "identity.password_change_failed";
    public const string PasswordReset = "identity.password_reset";
    public const string PasswordSetByAdmin = "identity.password_set_by_admin";
    public const string UserCreated = "identity.user_created";
    public const string UserUpdated = "identity.user_updated";
    public const string UserActivated = "identity.user_activated";
    public const string UserDeactivated = "identity.user_deactivated";
    public const string RoleCreated = "identity.role_created";

    /// <summary>Datos de la sesión afectada. Identifica la familia de tokens, nunca un token.</summary>
    internal static Dictionary<string, object?> Session(RefreshToken token) =>
        new() { ["sessionId"] = token.FamilyId };

    /// <summary>Datos auditables de una cuenta.</summary>
    internal static Dictionary<string, object?> Values(UserAccount account) => new()
    {
        ["email"] = account.Email,
        ["role"] = account.Role,
        ["isActive"] = account.IsActive,
    };

    /// <summary>Evento sobre un usuario.</summary>
    internal static AuditEntry OnUser(string eventType, UserId userId) =>
        new(eventType, UserEntity, userId.Value);
}
