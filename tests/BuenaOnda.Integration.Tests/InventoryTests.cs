using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace BuenaOnda.Integration.Tests;

public class InventoryTests(BuenaOndaApiFactory factory) : IClassFixture<BuenaOndaApiFactory>
{
    [Fact]
    public async Task Admin_moves_stock_and_defines_a_recipe_that_locks_the_base_unit()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var admin = factory.CreateClient();
        var login = await ReadAsync(await admin.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = factory.AdminEmail, password = factory.AdminPassword },
            cancellationToken));
        admin.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());

        var meat = await CreateIngredientAsync("Carne", "g");
        var meatId = meat.GetProperty("id").GetInt64();
        var breadId = (await CreateIngredientAsync("Pan", "u")).GetProperty("id").GetInt64();

        await ReadAsync(
            await admin.PostAsJsonAsync(
                $"/api/v1/ingredients/{meatId}/adjustments",
                new { quantityDelta = 1000.5m, reason = "Saldo inicial" },
                cancellationToken),
            HttpStatusCode.Created);
        await ReadAsync(
            await admin.PostAsJsonAsync(
                $"/api/v1/ingredients/{meatId}/waste",
                new { quantity = 150.25m, reason = "Vencida" },
                cancellationToken),
            HttpStatusCode.Created);

        // El saldo equivale a la suma de los movimientos.
        var stock = (await GetAsync($"/api/v1/ingredients/{meatId}")).GetProperty("stockQuantity").GetDecimal();
        var movements = await GetAsync($"/api/v1/ingredients/{meatId}/movements");
        Assert.Equal(850.25m, stock);
        Assert.Equal(
            stock,
            movements.GetProperty("items").EnumerateArray()
                .Sum(movement => movement.GetProperty("quantityDelta").GetDecimal()));

        var categoryId = (await ReadAsync(
            await admin.PostAsJsonAsync("/api/v1/categories", new { name = "Comidas" }, cancellationToken),
            HttpStatusCode.Created)).GetProperty("id").GetInt64();
        var itemId = (await ReadAsync(
            await admin.PostAsJsonAsync(
                "/api/v1/menu-items",
                new { categoryId, name = "Hamburguesa", price = 5000m },
                cancellationToken),
            HttpStatusCode.Created)).GetProperty("id").GetInt64();
        var recipePath = $"/api/v1/menu-items/{itemId}/recipe";

        await SetRecipeAsync((breadId, 2m));
        // El segundo reemplazo descarta la receta anterior.
        await SetRecipeAsync((breadId, 1m), (meatId, 150m));

        var recipe = await GetAsync(recipePath);
        Assert.Equal(
            [(meatId, 150m), (breadId, 1m)],
            recipe.GetProperty("items").EnumerateArray().Select(item => (
                item.GetProperty("ingredientId").GetInt64(),
                item.GetProperty("quantityRequired").GetDecimal())));

        // Pan no tiene movimientos: la unidad se bloquea solo por estar en la receta.
        var bread = await GetAsync($"/api/v1/ingredients/{breadId}");
        var rejected = await ReadAsync(
            await admin.PutAsJsonAsync(
                $"/api/v1/ingredients/{breadId}",
                new
                {
                    name = "Pan",
                    baseUnit = "kg",
                    unitPrice = 100m,
                    isActive = true,
                    version = bread.GetProperty("version").GetString(),
                },
                cancellationToken),
            HttpStatusCode.UnprocessableEntity);
        Assert.Equal("ingredients.base_unit_locked", rejected.GetProperty("code").GetString());

        var changes = await GetAsync(
            $"/api/v1/audit-events?entityType=recipe&entityId={itemId}&eventType=inventory.recipe_changed");
        Assert.Equal(2, changes.GetProperty("items").GetArrayLength());

        async Task<JsonElement> CreateIngredientAsync(string name, string baseUnit) =>
            await ReadAsync(
                await admin.PostAsJsonAsync(
                    "/api/v1/ingredients", new { name, baseUnit, unitPrice = 100m }, cancellationToken),
                HttpStatusCode.Created);

        async Task SetRecipeAsync(params (long IngredientId, decimal Quantity)[] lines)
        {
            var items = lines.Select(line => new
            {
                ingredientId = line.IngredientId,
                quantityRequired = line.Quantity,
            });
            await ReadAsync(await admin.PutAsJsonAsync(recipePath, new { items }, cancellationToken));
        }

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
