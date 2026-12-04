using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace BuenaOnda.Integration.Tests;

public class AdministrationTests(BuenaOndaApiFactory factory) : IClassFixture<BuenaOndaApiFactory>
{
    [Fact]
    public async Task Restaurant_is_configured_and_an_employee_is_linked_to_one_user()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateClient();
        var login = await ReadAsync(await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = factory.AdminEmail, password = factory.AdminPassword },
            cancellationToken));
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());

        // La configuración existe desde el arranque.
        var settings = await GetAsync("/api/v1/settings");
        Assert.Equal("America/Argentina/Buenos_Aires", settings.GetProperty("timeZone").GetString());
        var updated = await ReadAsync(await client.PutAsJsonAsync(
            "/api/v1/settings",
            new { name = "Buffet", currencyCode = "usd", requiresReversalApproval = true, version = settings.GetProperty("version").GetString() },
            cancellationToken));
        Assert.Equal("USD", updated.GetProperty("currencyCode").GetString());

        var newEmployee = new { employeeCode = "E1", firstName = "Ana", lastName = "Pérez" };
        var employee = await ReadAsync(
            await client.PostAsJsonAsync("/api/v1/employees", newEmployee, cancellationToken),
            HttpStatusCode.Created);
        var employeeId = employee.GetProperty("id").GetInt64();
        await AssertConflictAsync(
            await client.PostAsJsonAsync("/api/v1/employees", newEmployee, cancellationToken),
            "employees.code_taken");

        var admin = await GetAsync("/api/v1/auth/me");
        var cashier = await ReadAsync(
            await client.PostAsJsonAsync(
                "/api/v1/users", new { email = "caja@example.test", role = "CASHIER" }, cancellationToken),
            HttpStatusCode.Created);

        var linked = await ReadAsync(await LinkAsync(admin.GetProperty("userId").GetInt64()));
        Assert.Equal(employeeId, linked.GetProperty("employeeId").GetInt64());
        await AssertConflictAsync(
            await LinkAsync(cashier.GetProperty("id").GetInt64()),
            "employees.already_linked");

        Task<HttpResponseMessage> LinkAsync(long userId) =>
            client.PutAsJsonAsync($"/api/v1/users/{userId}/employee", new { employeeId }, cancellationToken);

        Task<JsonElement> GetAsync(string path) =>
            client.GetFromJsonAsync<JsonElement>(path, cancellationToken);

        async Task<JsonElement> ReadAsync(
            HttpResponseMessage response,
            HttpStatusCode expected = HttpStatusCode.OK)
        {
            Assert.Equal(expected, response.StatusCode);
            return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        }

        async Task AssertConflictAsync(HttpResponseMessage response, string code)
        {
            var problem = await ReadAsync(response, HttpStatusCode.Conflict);
            Assert.Equal(code, problem.GetProperty("code").GetString());
        }
    }
}
