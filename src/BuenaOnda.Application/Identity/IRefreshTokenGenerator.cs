namespace BuenaOnda.Application.Identity;

/// <summary>
/// Valores de los refresh tokens.
/// </summary>
public interface IRefreshTokenGenerator
{
    /// <summary>Valor aleatorio nuevo junto con su hash.</summary>
    GeneratedRefreshToken Generate();

    /// <summary>Hash con el que se guarda y se busca un token.</summary>
    string Hash(string value);
}

public sealed record GeneratedRefreshToken(string Value, string Hash);
