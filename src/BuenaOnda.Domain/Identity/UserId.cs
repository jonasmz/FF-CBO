namespace BuenaOnda.Domain.Identity;

/// <summary>
/// Identificador de un usuario: lo único que el dominio conoce de él.
/// </summary>
public readonly record struct UserId(long Value);
