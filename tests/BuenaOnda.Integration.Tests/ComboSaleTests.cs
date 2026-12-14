using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace BuenaOnda.Integration.Tests;

public class ComboSaleTests(BuenaOndaApiFactory factory) : IClassFixture<BuenaOndaApiFactory>
{
    [Fact]
    public async Task A_combo_adds_its_lines_with_its_discount_is_changed_as_a_whole_and_completes()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var admin = factory.CreateClient();
        var login = await ReadAsync(await admin.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = factory.AdminEmail, password = factory.AdminPassword },
            cancellationToken));
        admin.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());

        var categoryId = await CreateAsync("/api/v1/categories", new { name = "Combos" });
        var burgerId = await CreateAsync(
            "/api/v1/menu-items", new { categoryId, name = "Hamburguesa doble", price = 10.05m });
        var friesId = await CreateAsync(
            "/api/v1/menu-items", new { categoryId, name = "Papas grandes", price = 3.30m });
        var comboId = await CreateAsync(
            "/api/v1/combos",
            new
            {
                name = "Combo doble",
                discountType = "PERCENTAGE",
                discountValue = 15m,
                items = new[] { new { menuItemId = burgerId, quantity = 1m }, new { menuItemId = friesId, quantity = 1m } },
            });
        // La carta pública lo muestra sin sesión (15 % de 13,35 = 2,00) mientras sus productos se ofrezcan.
        using var visitor = factory.CreateClient();
        var shown = (await visitor.GetFromJsonAsync<JsonElement>("/api/v1/public/combos", cancellationToken))[0];
        Assert.Equal((13.35m, 11.35m), (
            shown.GetProperty("listPrice").GetDecimal(), shown.GetProperty("finalPrice").GetDecimal()));
        // Su imagen propia la ve la carta.
        using var form = new MultipartFormDataContent
        {
            { new ByteArrayContent([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]), "file", "combo.png" },
        };
        await ReadAsync(await admin.PutAsync($"/api/v1/combos/{comboId}/image", form, cancellationToken));
        var imageUrl = (await visitor.GetFromJsonAsync<JsonElement>("/api/v1/public/combos", cancellationToken))[0]
            .GetProperty("imageUrl").GetString();
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync(imageUrl, cancellationToken)).StatusCode);

        await ReadAsync(await admin.PutAsJsonAsync(
            $"/api/v1/menu-items/{friesId}/availability", new { isAvailable = false }, cancellationToken));
        Assert.Empty((await visitor.GetFromJsonAsync<JsonElement>("/api/v1/public/combos", cancellationToken))
            .EnumerateArray());
        await ReadAsync(await admin.PutAsJsonAsync(
            $"/api/v1/menu-items/{friesId}/availability", new { isAvailable = true }, cancellationToken));

        var discountId = await CreateAsync(
            "/api/v1/discounts", new { name = "Combo diez", discountType = "PERCENTAGE", value = 10m });
        var saleId = await CreateAsync("/api/v1/sales", new { saleType = "DIRECT" });
        var salePath = $"/api/v1/sales/{saleId}";

        // Dos combos: líneas al doble y 15 % de 26,70 = 4,005, redondeado a 4,01.
        var sale = await ReadAsync(await PostAsync($"{salePath}/combos", new { comboId, quantity = 2 }));
        var combo = sale.GetProperty("combos")[0];
        var saleComboId = combo.GetProperty("saleComboId").GetInt64();
        var items = sale.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal([2m, 2m], items.Select(item => item.GetProperty("quantity").GetDecimal()));
        Assert.All(items, item => Assert.Equal(saleComboId, item.GetProperty("saleComboId").GetInt64()));
        Assert.Equal((26.70m, 4.01m, 22.69m), (
            combo.GetProperty("listAmount").GetDecimal(),
            combo.GetProperty("discountAmount").GetDecimal(),
            combo.GetProperty("totalAmount").GetDecimal()));
        Assert.Equal(22.69m, sale.GetProperty("totalAmount").GetDecimal());

        // Sus líneas no se editan solas y no admite descuentos generales.
        await AssertErrorAsync(
            await admin.DeleteAsync($"{salePath}/items/{items[0].GetProperty("id").GetInt64()}", cancellationToken),
            HttpStatusCode.Conflict,
            "sales.item_in_combo");
        await AssertErrorAsync(
            await PostAsync($"{salePath}/discounts", new { discountId }),
            HttpStatusCode.UnprocessableEntity,
            "sales.combo_with_discounts");

        // Tres combos: 40,05 − 6,01.
        sale = await ReadAsync(await admin.PutAsJsonAsync(
            $"{salePath}/combos/{saleComboId}", new { quantity = 3 }, cancellationToken));
        Assert.Equal(34.04m, sale.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(
            [3m, 3m],
            sale.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("quantity").GetDecimal()));

        sale = await ReadAsync(await admin.DeleteAsync($"{salePath}/combos/{saleComboId}", cancellationToken));
        Assert.Empty(sale.GetProperty("items").EnumerateArray());
        Assert.Empty(sale.GetProperty("combos").EnumerateArray());
        Assert.Equal(0m, sale.GetProperty("totalAmount").GetDecimal());

        // Tres combos de nuevo; se anula una hamburguesa, que devuelve su parte neta del descuento del combo:
        // 10,05 × 34,04 / 40,05 = 8,5418…
        var breadId = await CreateAsync(
            "/api/v1/ingredients", new { name = "Pan de combo", baseUnit = "u", unitPrice = 0.5m });
        await ReadAsync(await admin.PutAsJsonAsync(
            $"/api/v1/menu-items/{burgerId}/recipe",
            new { items = new[] { new { ingredientId = breadId, quantityRequired = 1m } } },
            cancellationToken));
        sale = await ReadAsync(await PostAsync($"{salePath}/combos", new { comboId, quantity = 3 }));
        var burgerItemId = sale.GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("menuItemId").GetInt64() == burgerId)
            .GetProperty("id").GetInt64();
        var voided = await ReadAsync(
            await PostAsync(
                $"{salePath}/adjustments",
                new { adjustmentType = "PRODUCT_VOID", saleItemId = burgerItemId, quantity = 1m, restock = true, reason = "Error" }),
            HttpStatusCode.Created);
        Assert.Equal(8.54m, voided.GetProperty("amount").GetDecimal());
        await ReadAsync(await admin.PostAsync(
            $"/api/v1/adjustments/{voided.GetProperty("id").GetInt64()}/confirm", null, cancellationToken));

        // Se cobra el resto y se completa: el asiento es por el total y se consumen dos panes.
        var cashId = (await GetAsync("/api/v1/payment-methods")).GetProperty("items").EnumerateArray()
            .First(method => method.GetProperty("affectsCashBalance").GetBoolean())
            .GetProperty("id").GetInt64();
        var sessionId = await CreateAsync("/api/v1/cash-sessions", new { openingAmount = 0m });
        await ReadAsync(await PostAsync($"{salePath}/payments", new { paymentMethodId = cashId, amount = 25.50m }));
        sale = await ReadAsync(await admin.PostAsync($"{salePath}/complete", null, cancellationToken));
        Assert.Equal("COMPLETED", sale.GetProperty("status").GetString());

        var result = (await GetAsync($"/api/v1/cash-sessions/{sessionId}/summary")).GetProperty("salesResult");
        Assert.Equal((34.04m, -8.54m, 25.50m), (
            result.GetProperty("salesAmount").GetDecimal(),
            result.GetProperty("productVoidsAmount").GetDecimal(),
            result.GetProperty("netAmount").GetDecimal()));
        Assert.Equal(
            -2m,
            (await GetAsync($"/api/v1/ingredients/{breadId}")).GetProperty("stockQuantity").GetDecimal());

        Task<JsonElement> GetAsync(string path) => admin.GetFromJsonAsync<JsonElement>(path, cancellationToken);

        Task<HttpResponseMessage> PostAsync(string path, object body) =>
            admin.PostAsJsonAsync(path, body, cancellationToken);

        async Task<long> CreateAsync(string path, object body) =>
            (await ReadAsync(await PostAsync(path, body), HttpStatusCode.Created))
                .GetProperty("id").GetInt64();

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
