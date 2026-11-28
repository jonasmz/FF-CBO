using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using BuenaOnda.Application.Identity;

namespace BuenaOnda.Infrastructure.Identity;

internal sealed class RefreshTokenGenerator : IRefreshTokenGenerator
{
    private const int TokenBytes = 32;

    public GeneratedRefreshToken Generate()
    {
        var value = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));
        return new GeneratedRefreshToken(value, Hash(value));
    }

    // SHA-256 sin sal basta: el valor es aleatorio y largo, no se puede adivinar a partir del hash.
    public string Hash(string value) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
