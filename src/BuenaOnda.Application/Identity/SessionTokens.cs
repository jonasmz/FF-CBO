namespace BuenaOnda.Application.Identity;

/// <summary>
/// Credenciales de una sesión iniciada o renovada.
/// </summary>
public sealed record SessionTokens(AccessToken Access, IssuedRefreshToken Refresh);

/// <summary>Refresh token recién emitido: es la única vez que se conoce su valor.</summary>
public sealed record IssuedRefreshToken(string Value, DateTimeOffset ExpiresAt);

/// <summary>Duración de los refresh tokens.</summary>
public sealed record RefreshTokenPolicy(TimeSpan Lifetime);
