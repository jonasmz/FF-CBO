using System.Globalization;
using System.Security.Claims;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Identity;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Api.Identity;

/// <summary>
/// Usuario de la solicitud, según los datos de su access token.
/// </summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal =>
        accessor.HttpContext?.User is { Identity.IsAuthenticated: true } principal ? principal : null;

    public bool IsAuthenticated => Principal is not null;

    public UserId? UserId =>
        long.TryParse(
            Principal?.FindFirstValue(AccessTokenClaims.UserId),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var id)
            ? new UserId(id)
            : null;

    public Role? Role => RoleCodes.FromCode(Principal?.FindFirstValue(AccessTokenClaims.Role));
}
