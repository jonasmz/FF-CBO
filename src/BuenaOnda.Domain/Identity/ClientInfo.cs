using System.Net;

namespace BuenaOnda.Domain.Identity;

/// <summary>
/// Origen de una solicitud de sesión.
/// </summary>
public sealed record ClientInfo(IPAddress? IpAddress, string? UserAgent);
