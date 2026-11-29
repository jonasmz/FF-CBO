using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace BuenaOnda.Integration.Tests;

public class CashTests(BuenaOndaApiFactory factory) : IClassFixture<BuenaOndaApiFactory>
{
    [Fact]
    public async Task Admin_opens_the_cash_register_moves_cash_and_closes_it_with_the_count()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var admin = factory.CreateClient();
        var login = await ReadAsync(await admin.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = factory.AdminEmail, password = factory.AdminPassword },
            cancellationToken));
        admin.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());

        // Los medios iniciales: solo el efectivo mueve la caja.
        var methods = await GetAsync("/api/v1/payment-methods");
        Assert.Equal(4, methods.GetProperty("total").GetInt32());
        Assert.Equal(
            ["CASH"],
            methods.GetProperty("items").EnumerateArray()
                .Where(method => method.GetProperty("affectsCashBalance").GetBoolean())
                .Select(method => method.GetProperty("code").GetString()!));

        var session = await ReadAsync(
            await PostAsync("/api/v1/cash-sessions", new { openingAmount = 1000m }),
            HttpStatusCode.Created);
        var sessionPath = $"/api/v1/cash-sessions/{session.GetProperty("id").GetInt64()}";
        await AssertErrorAsync(
            await PostAsync("/api/v1/cash-sessions", new { openingAmount = 0m }),
            HttpStatusCode.Conflict,
            "cash.session_already_open");

        await ReadAsync(await MoveAsync("CASH_IN", 500m, "Cambio"), HttpStatusCode.Created);
        await ReadAsync(await MoveAsync("CASH_OUT", 200m, "Hielo"), HttpStatusCode.Created);
        await AssertErrorAsync(
            await MoveAsync("CASH_OUT", 1300.01m, "Retiro"),
            HttpStatusCode.UnprocessableEntity,
            "cash.insufficient_cash");

        var closed = await ReadAsync(await PostAsync($"{sessionPath}/close", new { countedAmount = 1250m }));
        Assert.Equal("CLOSED", closed.GetProperty("status").GetString());
        Assert.Equal(1300m, closed.GetProperty("expectedClosingAmount").GetDecimal());
        Assert.Equal(-50m, closed.GetProperty("differenceAmount").GetDecimal());

        await AssertErrorAsync(
            await MoveAsync("CASH_IN", 1m, "Tarde"), HttpStatusCode.Conflict, "cash.session_closed");

        // Quedan solo los dos movimientos aceptados, con su signo.
        var entries = await GetAsync($"{sessionPath}/entries");
        Assert.Equal(
            [("CASH_OUT", -200m), ("CASH_IN", 500m)],
            entries.GetProperty("items").EnumerateArray().Select(entry => (
                entry.GetProperty("entryType").GetString()!,
                entry.GetProperty("amount").GetDecimal())));

        var events = await GetAsync("/api/v1/audit-events?entityType=cash_register_session");
        Assert.Equal(
            ["cash.movement_recorded", "cash.movement_recorded", "cash.session_closed", "cash.session_opened"],
            events.GetProperty("items").EnumerateArray()
                .Select(auditEvent => auditEvent.GetProperty("eventType").GetString()!)
                .Order(StringComparer.Ordinal));

        Task<HttpResponseMessage> PostAsync(string path, object body) =>
            admin.PostAsJsonAsync(path, body, cancellationToken);

        Task<HttpResponseMessage> MoveAsync(string entryType, decimal amount, string description) =>
            PostAsync($"{sessionPath}/movements", new { entryType, amount, description });

        Task<JsonElement> GetAsync(string path) => admin.GetFromJsonAsync<JsonElement>(path, cancellationToken);

        async Task<JsonElement> ReadAsync(
            HttpResponseMessage response,
            HttpStatusCode expected = HttpStatusCode.OK)
        {
            Assert.Equal(expected, response.StatusCode);
            return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        }

        async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode expected, string code) =>
            Assert.Equal(code, (await ReadAsync(response, expected)).GetProperty("code").GetString());
    }
}
