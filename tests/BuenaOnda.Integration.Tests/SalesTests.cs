using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace BuenaOnda.Integration.Tests;

public class SalesTests(BuenaOndaApiFactory factory) : IClassFixture<BuenaOndaApiFactory>
{
    [Fact]
    public async Task A_day_of_sales_consumes_stock_and_closes_the_cash_register_without_difference()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var admin = factory.CreateClient();
        var login = await ReadAsync(await admin.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = factory.AdminEmail, password = factory.AdminPassword },
            cancellationToken));
        admin.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());

        // Un producto que consume un pan, una mesa y un descuento del 10 %.
        var categoryId = await CreateAsync("/api/v1/categories", new { name = "Comidas" });
        var burgerId = await CreateAsync(
            "/api/v1/menu-items", new { categoryId, name = "Hamburguesa", price = 10m });
        var breadId = await CreateAsync(
            "/api/v1/ingredients", new { name = "Pan", baseUnit = "u", unitPrice = 0.5m });
        await ReadAsync(await admin.PutAsJsonAsync(
            $"/api/v1/menu-items/{burgerId}/recipe",
            new { items = new[] { new { ingredientId = breadId, quantityRequired = 1m } } },
            cancellationToken));
        var tableId = await CreateAsync("/api/v1/tables", new { tableNumber = 1, capacity = 4 });
        var discountId = await CreateAsync(
            "/api/v1/discounts", new { name = "Diez", discountType = "PERCENTAGE", value = 10m });
        var methods = (await GetAsync("/api/v1/payment-methods"))
            .GetProperty("items").EnumerateArray().ToList();
        var cashId = methods.First(method => method.GetProperty("affectsCashBalance").GetBoolean())
            .GetProperty("id").GetInt64();
        var cardId = methods.First(method => !method.GetProperty("affectsCashBalance").GetBoolean())
            .GetProperty("id").GetInt64();

        var sessionId = await CreateAsync("/api/v1/cash-sessions", new { openingAmount = 1000m });
        var saleId = await CreateAsync("/api/v1/sales", new { saleType = "TABLE", tableId });
        var salePath = $"/api/v1/sales/{saleId}";
        await AssertErrorAsync(
            await PostAsync("/api/v1/sales", new { saleType = "TABLE", tableId }),
            HttpStatusCode.Conflict,
            "sales.table_occupied");

        await ReadAsync(await PostAsync($"{salePath}/items", new { menuItemId = burgerId, quantity = 2m }));
        await ReadAsync(await PostAsync($"{salePath}/discounts", new { discountId }));
        await ReadAsync(await PostAsync($"{salePath}/payments", new { paymentMethodId = cashId, amount = 10m }));
        var paid = await ReadAsync(
            await PostAsync($"{salePath}/payments", new { paymentMethodId = cardId, amount = 8m }));
        Assert.Equal(18m, paid.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(0m, paid.GetProperty("balanceAmount").GetDecimal());

        var completed = await ReadAsync(await admin.PostAsync($"{salePath}/complete", null, cancellationToken));
        Assert.Equal("COMPLETED", completed.GetProperty("status").GetString());
        await AssertErrorAsync(
            await admin.PostAsync($"{salePath}/complete", null, cancellationToken),
            HttpStatusCode.Conflict,
            "sales.already_completed");

        // La mesa quedó libre: otra venta se abre y se cancela sin tocar la caja ni el stock.
        var cancelledId = await CreateAsync("/api/v1/sales", new { saleType = "TABLE", tableId });
        await ReadAsync(await PostAsync(
            $"/api/v1/sales/{cancelledId}/items", new { menuItemId = burgerId, quantity = 1m }));
        await ReadAsync(await PostAsync($"/api/v1/sales/{cancelledId}/cancel", new { reason = "Se fueron" }));

        var cancelled = await GetAsync("/api/v1/sales?status=CANCELLED");
        Assert.Equal(
            [cancelledId],
            cancelled.GetProperty("items").EnumerateArray().Select(sale => sale.GetProperty("id").GetInt64()));

        // Un asiento por la venta completada, un consumo y nada de la cancelada.
        var entries = await GetAsync($"/api/v1/cash-sessions/{sessionId}/entries");
        Assert.Equal(
            [("SALE", 18m, saleId)],
            entries.GetProperty("items").EnumerateArray().Select(entry => (
                entry.GetProperty("entryType").GetString()!,
                entry.GetProperty("amount").GetDecimal(),
                entry.GetProperty("saleId").GetInt64())));
        var movements = await GetAsync($"/api/v1/ingredients/{breadId}/movements");
        Assert.Equal(
            [("SALE", -2m)],
            movements.GetProperty("items").EnumerateArray().Select(movement => (
                movement.GetProperty("movementType").GetString()!,
                movement.GetProperty("quantityDelta").GetDecimal())));
        Assert.Equal(
            -2m,
            (await GetAsync($"/api/v1/ingredients/{breadId}")).GetProperty("stockQuantity").GetDecimal());

        // Una venta completada sin cobrar queda con deuda; la cobrada por completo y la cancelada, no.
        var debtId = await CreateAsync("/api/v1/sales", new { saleType = "DIRECT" });
        await ReadAsync(await PostAsync($"/api/v1/sales/{debtId}/items", new { menuItemId = burgerId, quantity = 1m }));
        await ReadAsync(await admin.PostAsync($"/api/v1/sales/{debtId}/complete", null, cancellationToken));
        var withDebt = await GetAsync("/api/v1/sales?withDebt=true");
        Assert.Equal(
            [debtId],
            withDebt.GetProperty("items").EnumerateArray().Select(sale => sale.GetProperty("id").GetInt64()));
        Assert.Equal(10m, withDebt.GetProperty("items")[0].GetProperty("balanceAmount").GetDecimal());
        Assert.Empty((await GetAsync("/api/v1/sales?withDebt=true&status=OPEN")).GetProperty("items").EnumerateArray());

        // Cobrar la deuda la saca del filtro.
        await ReadAsync(await PostAsync($"/api/v1/sales/{debtId}/payments", new { paymentMethodId = cardId, amount = 10m }));
        Assert.Empty((await GetAsync("/api/v1/sales?withDebt=true")).GetProperty("items").EnumerateArray());

        // Solo el cobro en efectivo suma al esperado: apertura más 10.
        var closed = await ReadAsync(
            await PostAsync($"/api/v1/cash-sessions/{sessionId}/close", new { countedAmount = 1010m }));
        Assert.Equal(1010m, closed.GetProperty("expectedClosingAmount").GetDecimal());
        Assert.Equal(0m, closed.GetProperty("differenceAmount").GetDecimal());

        Task<HttpResponseMessage> PostAsync(string path, object body) =>
            admin.PostAsJsonAsync(path, body, cancellationToken);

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

        async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode expected, string code) =>
            Assert.Equal(code, (await ReadAsync(response, expected)).GetProperty("code").GetString());
    }
}
