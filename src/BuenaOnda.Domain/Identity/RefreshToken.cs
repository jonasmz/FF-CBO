using System.Net;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Identity;

/// <summary>
/// Token de renovación de sesión. Se usa una sola vez: al rotarlo queda revocado y lo reemplaza otro de
/// la misma familia.
/// </summary>
/// <remarks>Solo conserva el hash; el valor lo tiene únicamente el cliente.</remarks>
public sealed class RefreshToken : Entity<long>
{
    private const int UserAgentMaxLength = 512;

    // Para reconstruirlo desde la persistencia.
    private RefreshToken()
    {
    }

    private RefreshToken(
        UserId userId,
        Guid familyId,
        string tokenHash,
        DateTimeOffset createdAt,
        TimeSpan lifetime,
        ClientInfo client)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(lifetime, TimeSpan.Zero);

        UserId = userId;
        FamilyId = familyId;
        TokenHash = tokenHash;
        CreatedAt = createdAt;
        ExpiresAt = createdAt + lifetime;
        IpAddress = client.IpAddress;
        UserAgent = client.UserAgent is { Length: > UserAgentMaxLength } userAgent
            ? userAgent[..UserAgentMaxLength]
            : client.UserAgent;
    }

    public UserId UserId { get; private set; }

    /// <summary>Identifica los tokens surgidos de un mismo inicio de sesión.</summary>
    public Guid FamilyId { get; private set; }

    public string TokenHash { get; private set; } = null!;

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    /// <summary>Token que lo reemplazó al rotarlo.</summary>
    public RefreshToken? ReplacedBy { get; private set; }

    /// <summary>Si ya se usó para renovar la sesión: presentarlo otra vez es una reutilización.</summary>
    public bool WasRotated => ReplacedBy is not null;

    public IPAddress? IpAddress { get; private set; }

    public string? UserAgent { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Primer token de una sesión nueva.</summary>
    public static RefreshToken StartFamily(
        UserId userId,
        string tokenHash,
        DateTimeOffset now,
        TimeSpan lifetime,
        ClientInfo client) =>
        new(userId, Guid.NewGuid(), tokenHash, now, lifetime, client);

    /// <summary>Si todavía se puede usar: no está revocado ni vencido.</summary>
    public bool IsActive(DateTimeOffset now) => RevokedAt is null && now < ExpiresAt;

    /// <summary>
    /// Revoca este token y devuelve su reemplazo en la misma familia.
    /// </summary>
    public RefreshToken Rotate(string tokenHash, DateTimeOffset now, TimeSpan lifetime, ClientInfo client)
    {
        if (!IsActive(now))
        {
            throw new InvalidOperationException("Solo se puede rotar un token activo.");
        }

        var replacement = new RefreshToken(UserId, FamilyId, tokenHash, now, lifetime, client);
        ReplacedBy = replacement;
        RevokedAt = now;
        return replacement;
    }

    /// <summary>Revoca el token. Si ya lo estaba, conserva la fecha original.</summary>
    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
