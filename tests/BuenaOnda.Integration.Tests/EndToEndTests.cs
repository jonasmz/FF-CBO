using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace BuenaOnda.Integration.Tests;

public class EndToEndTests(BuenaOndaApiFactory factory) : IClassFixture<BuenaOndaApiFactory>
{
    [Fact]
    public async Task Purchase_sale_reversals_and_closing_keep_stock_and_cash_consistent()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var admin = factory.CreateClient();
        var login = await ReadAsync(await admin.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = factory.AdminEmail, password = factory.AdminPassword },
            cancellationToken));
        admin.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());

        // Compra: ingresan 100 panes a 0,80.
        var categoryId = await CreateAsync("/api/v1/categories", new { name = "Comidas" });
        var burgerId = await CreateAsync(
            "/api/v1/menu-items", new { categoryId, name = "Hamburguesa", price = 10m });
        var breadId = await CreateAsync(
            "/api/v1/ingredients", new { name = "Pan", baseUnit = "u", unitPrice = 0.5m });
        await ReadAsync(await admin.PutAsJsonAsync(
            $"/api/v1/menu-items/{burgerId}/recipe",
            new { items = new[] { new { ingredientId = breadId, quantityRequired = 1m } } },
            cancellationToken));
        var supplierId = await CreateAsync("/api/v1/suppliers", new { name = "Panadería" });
        var orderId = await CreateAsync(
            "/api/v1/purchase-orders",
            new { supplierId, items = new[] { new { ingredientId = breadId, quantity = 100m, unitPrice = 0.8m } } });
        await TransitionAsync($"/api/v1/purchase-orders/{orderId}/order");
        await TransitionAsync($"/api/v1/purchase-orders/{orderId}/receive");

        // Apertura, venta de 5 por 50 y cobro anticipado de 30 en efectivo.
        var methods = (await GetAsync("/api/v1/payment-methods"))
            .GetProperty("items").EnumerateArray().ToList();
        var cashId = methods.First(method => method.GetProperty("affectsCashBalance").GetBoolean())
            .GetProperty("id").GetInt64();
        var sessionId = await CreateAsync("/api/v1/cash-sessions", new { openingAmount = 1000m });
        var tableId = await CreateAsync("/api/v1/tables", new { tableNumber = 1, capacity = 4 });
        var saleId = await CreateAsync("/api/v1/sales", new { saleType = "TABLE", tableId });
        var salePath = $"/api/v1/sales/{saleId}";
        var sale = await ReadAsync(
            await PostAsync($"{salePath}/items", new { menuItemId = burgerId, quantity = 5m }));
        var itemId = sale.GetProperty("items")[0].GetProperty("id").GetInt64();
        await ReadAsync(await PostAsync($"{salePath}/payments", new { paymentMethodId = cashId, amount = 30m }));

        // Anulación con reposición, venta completada y reintegro de una unidad.
        var adjustmentId = await CreateAsync(
            $"{salePath}/adjustments",
            new { adjustmentType = "PRODUCT_VOID", saleItemId = itemId, quantity = 1m, restock = true, reason = "Error" });
        await TransitionAsync($"/api/v1/adjustments/{adjustmentId}/confirm");
        await TransitionAsync($"{salePath}/complete");
        var refundId = await CreateAsync(
            $"{salePath}/refunds",
            new
            {
                reason = "Frío",
                items = new[] { new { saleItemId = itemId, quantity = 1m, unitAmount = 10m, restock = true } },
            });
        await ReadAsync(await PostAsync(
            $"/api/v1/refunds/{refundId}/confirm",
            new { payments = new[] { new { paymentMethodId = cashId, amount = 10m } } }));

        var summary = await GetAsync($"/api/v1/cash-sessions/{sessionId}/summary");
        Assert.Equal(30m, summary.GetProperty("salesResult").GetProperty("netAmount").GetDecimal());

        // Cierre: 1000 + 30 − 10.
        var closed = await ReadAsync(
            await PostAsync($"/api/v1/cash-sessions/{sessionId}/close", new { countedAmount = 1020m }));
        Assert.Equal(1020m, closed.GetProperty("expectedClosingAmount").GetDecimal());
        Assert.Equal(0m, closed.GetProperty("differenceAmount").GetDecimal());

        // 100 comprados, 4 consumidos y 1 devuelto.
        var bread = await GetAsync($"/api/v1/ingredients/{breadId}");
        Assert.Equal(97m, bread.GetProperty("stockQuantity").GetDecimal());
        Assert.Equal(0.8m, bread.GetProperty("unitPrice").GetDecimal());

        Task<HttpResponseMessage> PostAsync(string path, object body) =>
            admin.PostAsJsonAsync(path, body, cancellationToken);

        // Las transiciones no reciben cuerpo.
        async Task TransitionAsync(string path) =>
            await ReadAsync(await admin.PostAsync(path, null, cancellationToken));

        async Task<long> CreateAsync(string path, object body) =>
            (await ReadAsync(await PostAsync(path, body), HttpStatusCode.Created))
                .GetProperty("id").GetInt64();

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
