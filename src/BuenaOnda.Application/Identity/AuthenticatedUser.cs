using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Usuario cuya identidad se comprobó.
/// </summary>
public sealed record AuthenticatedUser(UserId Id, string Email, Role Role);
