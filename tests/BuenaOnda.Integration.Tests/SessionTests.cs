using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace BuenaOnda.Integration.Tests;

public class SessionTests(BuenaOndaApiFactory factory) : IClassFixture<BuenaOndaApiFactory>
{
    [Fact]
    public async Task Session_is_started_renewed_and_closed()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateClient();
        var credentials = new { email = factory.AdminEmail, password = factory.AdminPassword };

        var rejected = await client.PostAsJsonAsync(
            "/api/v1/auth/login", new { email = factory.AdminEmail, password = "incorrecta" }, cancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);

        var first = await ReadTokensAsync(
            await client.PostAsJsonAsync("/api/v1/auth/login", credentials, cancellationToken));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", first.Access);

        var session = await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/me", cancellationToken);
        Assert.Equal("ADMIN", session.GetProperty("role").GetString());

        // El intento fallido con el correo de una cuenta registrada queda a nombre de esa cuenta.
        var failed = (await client.GetFromJsonAsync<JsonElement>(
            "/api/v1/audit-events?eventType=identity.login_failed", cancellationToken)).GetProperty("items")[0];
        Assert.Equal("USER", failed.GetProperty("actorType").GetString());
        Assert.Equal(failed.GetProperty("userId").GetInt64(), failed.GetProperty("entityId").GetInt64());

        var second = await ReadTokensAsync(await RefreshAsync(first.Refresh));
        Assert.NotEqual(first.Refresh, second.Refresh);

        // Reutilizar el token ya rotado se rechaza y revoca también a su reemplazo.
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(first.Refresh)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(second.Refresh)).StatusCode);

        var third = await ReadTokensAsync(
            await client.PostAsJsonAsync("/api/v1/auth/login", credentials, cancellationToken));
        var logout = await client.PostAsJsonAsync(
            "/api/v1/auth/logout", new { refreshToken = third.Refresh }, cancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(third.Refresh)).StatusCode);

        Task<HttpResponseMessage> RefreshAsync(string refreshToken) =>
            client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken }, cancellationToken);

        async Task<(string Access, string Refresh)> ReadTokensAsync(HttpResponseMessage response)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
            return (body.GetProperty("accessToken").GetString()!, body.GetProperty("refreshToken").GetString()!);
        }
    }
}
