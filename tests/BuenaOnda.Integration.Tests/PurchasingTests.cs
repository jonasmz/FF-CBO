using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace BuenaOnda.Integration.Tests;

public class PurchasingTests(BuenaOndaApiFactory factory) : IClassFixture<BuenaOndaApiFactory>
{
    [Fact]
    public async Task Admin_orders_from_a_supplier_and_receiving_adds_the_stock_once()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var admin = factory.CreateClient();
        var login = await ReadAsync(await admin.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = factory.AdminEmail, password = factory.AdminPassword },
            cancellationToken));
        admin.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());

        var supplierId = (await ReadAsync(
            await admin.PostAsJsonAsync("/api/v1/suppliers", new { name = "Distribuidora" }, cancellationToken),
            HttpStatusCode.Created)).GetProperty("id").GetInt64();
        var cheeseId = (await ReadAsync(
            await admin.PostAsJsonAsync(
                "/api/v1/ingredients",
                new { name = "Queso", baseUnit = "g", unitPrice = 1m },
                cancellationToken),
            HttpStatusCode.Created)).GetProperty("id").GetInt64();

        // El ingrediente se repite: ingresan las dos líneas y queda el precio de la segunda.
        var order = await ReadAsync(
            await admin.PostAsJsonAsync(
                "/api/v1/purchase-orders",
                new
                {
                    supplierId,
                    items = new[]
                    {
                        new { ingredientId = cheeseId, quantity = 1000m, unitPrice = 2.5m },
                        new { ingredientId = cheeseId, quantity = 500.5m, unitPrice = 3m },
                    },
                },
                cancellationToken),
            HttpStatusCode.Created);
        var orderPath = $"/api/v1/purchase-orders/{order.GetProperty("id").GetInt64()}";
        Assert.Equal(4001.50m, order.GetProperty("totalAmount").GetDecimal());

        await ReadAsync(await PostAsync($"{orderPath}/order"));
        var received = await ReadAsync(await PostAsync($"{orderPath}/receive"));
        Assert.Equal("RECEIVED", received.GetProperty("status").GetString());

        var rejected = await ReadAsync(await PostAsync($"{orderPath}/receive"), HttpStatusCode.Conflict);
        Assert.Equal("purchase_orders.invalid_transition", rejected.GetProperty("code").GetString());

        var cheese = await GetAsync($"/api/v1/ingredients/{cheeseId}");
        Assert.Equal(1500.5m, cheese.GetProperty("stockQuantity").GetDecimal());
        Assert.Equal(3m, cheese.GetProperty("unitPrice").GetDecimal());

        // El segundo intento no agregó movimientos.
        var movements = await GetAsync($"/api/v1/ingredients/{cheeseId}/movements");
        Assert.Equal(
            [("PURCHASE", 500.5m, 3m), ("PURCHASE", 1000m, 2.5m)],
            movements.GetProperty("items").EnumerateArray().Select(movement => (
                movement.GetProperty("movementType").GetString()!,
                movement.GetProperty("quantityDelta").GetDecimal(),
                movement.GetProperty("unitCost").GetDecimal())));

        var events = await GetAsync(
            "/api/v1/audit-events?entityType=purchase_order&eventType=purchases.received");
        Assert.Equal(1, events.GetProperty("items").GetArrayLength());

        // Las transiciones no reciben cuerpo.
        Task<HttpResponseMessage> PostAsync(string path) => admin.PostAsync(path, null, cancellationToken);

        Task<JsonElement> GetAsync(string path) => admin.GetFromJsonAsync<JsonElement>(path, cancellationToken);

        async Task<JsonElement> ReadAsync(
            HttpResponseMessage response,
            HttpStatusCode expected = HttpStatusCode.OK)
        {
            Assert.Equal(expected, response.StatusCode);
            return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        }
    }
}
