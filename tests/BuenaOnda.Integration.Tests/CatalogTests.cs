using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BuenaOnda.Application.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Integration.Tests;

public class CatalogTests(BuenaOndaApiFactory factory) : IClassFixture<BuenaOndaApiFactory>
{
    [Fact]
    public async Task Admin_manages_menu_and_tables_and_cashier_can_only_read_them()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var admin = await SignInAsync(factory.AdminEmail, factory.AdminPassword);

        var category = await ReadAsync(
            await admin.PostAsJsonAsync("/api/v1/categories", new { name = "Bebidas" }, cancellationToken),
            HttpStatusCode.Created);
        var categoryId = category.GetProperty("id").GetInt64();
        await AssertConflictAsync(
            await admin.PostAsJsonAsync("/api/v1/categories", new { name = "bebidas " }, cancellationToken),
            "categories.name_taken");

        var newItem = new { categoryId, sku = "AGUA", name = "Agua", price = 1000m };
        var item = await ReadAsync(
            await admin.PostAsJsonAsync("/api/v1/menu-items", newItem, cancellationToken),
            HttpStatusCode.Created);
        var itemId = item.GetProperty("id").GetInt64();
        await AssertConflictAsync(
            await admin.PostAsJsonAsync("/api/v1/menu-items", newItem, cancellationToken),
            "menu_items.sku_taken");

        var itemUpdate = new
        {
            categoryId,
            sku = "AGUA",
            name = "Agua",
            price = 1200m,
            version = item.GetProperty("version").GetString(),
        };
        await ReadAsync(
            await admin.PutAsJsonAsync($"/api/v1/menu-items/{itemId}", itemUpdate, cancellationToken));

        var priceChanges = await GetAsync(
            admin,
            $"/api/v1/audit-events?entityType=menu_item&entityId={itemId}&eventType=catalog.price_changed");
        var priceChange = Assert.Single(priceChanges.GetProperty("items").EnumerateArray());
        Assert.Equal(1000m, priceChange.GetProperty("oldValues").GetProperty("price").GetDecimal());
        Assert.Equal(1200m, priceChange.GetProperty("newValues").GetProperty("price").GetDecimal());

        // Catálogo público: sin autenticación, solo lo que se ofrece y sin datos internos (SKU).
        using var visitor = factory.CreateClient();
        var publicCategories = await ReadAsync(await visitor.GetAsync("/api/v1/public/categories", cancellationToken));
        Assert.Contains(publicCategories.EnumerateArray(), c => c.GetProperty("id").GetInt64() == categoryId);
        var found = await ReadAsync(await visitor.GetAsync(
            $"/api/v1/public/menu-items?categoryId={categoryId}&search=AGU", cancellationToken));
        var publicItem = Assert.Single(found.GetProperty("items").EnumerateArray());
        Assert.Equal("Agua", publicItem.GetProperty("name").GetString());
        Assert.False(publicItem.TryGetProperty("sku", out _));
        Assert.Empty((await ReadAsync(await visitor.GetAsync(
            "/api/v1/public/menu-items?search=zzz", cancellationToken))).GetProperty("items").EnumerateArray());
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await visitor.GetAsync("/api/v1/menu-items", cancellationToken)).StatusCode);

        // Imagen ilustrativa: se reconoce por el contenido y el catálogo público la sirve versionada.
        static MultipartFormDataContent Upload(byte[] bytes, string fileName)
        {
            var form = new MultipartFormDataContent();
            form.Add(new ByteArrayContent(bytes), "file", fileName);
            return form;
        }

        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await admin.PutAsync($"/api/v1/menu-items/{itemId}/image", Upload("no es una imagen"u8.ToArray(), "a.png"), cancellationToken)).StatusCode);
        var withImage = await ReadAsync(
            await admin.PutAsync($"/api/v1/menu-items/{itemId}/image", Upload(png, "agua.png"), cancellationToken));
        var imageUrl = withImage.GetProperty("imageUrl").GetString()!;
        Assert.StartsWith($"/api/v1/public/menu-items/{itemId}/image?v=", imageUrl);
        using var image = await visitor.GetAsync(imageUrl, cancellationToken);
        Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);
        Assert.Equal(png, await image.Content.ReadAsByteArrayAsync(cancellationToken));
        var listed = (await ReadAsync(await visitor.GetAsync(
            $"/api/v1/public/menu-items?categoryId={categoryId}", cancellationToken)))
            .GetProperty("items")[0];
        Assert.Equal(imageUrl, listed.GetProperty("imageUrl").GetString());
        await ReadAsync(await admin.DeleteAsync($"/api/v1/menu-items/{itemId}/image", cancellationToken));
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await visitor.GetAsync($"/api/v1/public/menu-items/{itemId}/image", cancellationToken)).StatusCode);

        var newTable = new { tableNumber = 1, capacity = 4 };
        var table = await ReadAsync(
            await admin.PostAsJsonAsync("/api/v1/tables", newTable, cancellationToken),
            HttpStatusCode.Created);
        var tableId = table.GetProperty("id").GetInt64();
        await AssertConflictAsync(
            await admin.PostAsJsonAsync("/api/v1/tables", newTable, cancellationToken),
            "tables.number_taken");

        const string cashierEmail = "caja@example.test";
        await ReadAsync(
            await admin.PostAsJsonAsync(
                "/api/v1/users", new { email = cashierEmail, role = "CASHIER" }, cancellationToken),
            HttpStatusCode.Created);
        using var cashier = await SignInAsync(cashierEmail, await DefinePasswordAsync(cashierEmail));

        string[] readable =
        [
            "/api/v1/categories",
            "/api/v1/menu-items",
            $"/api/v1/menu-items/{itemId}",
            "/api/v1/tables",
        ];

        foreach (var path in readable)
        {
            await ReadAsync(await cashier.GetAsync(path, cancellationToken));
        }

        // Datos válidos: el rechazo se debe solo al rol.
        (HttpMethod Method, string Path, object Body)[] writes =
        [
            (HttpMethod.Post, "/api/v1/categories", new { name = "Postres" }),
            (HttpMethod.Put, $"/api/v1/categories/{categoryId}",
                new { name = "Postres", isActive = true, version = "1" }),
            (HttpMethod.Post, "/api/v1/menu-items", new { categoryId, name = "Soda", price = 1m }),
            (HttpMethod.Put, $"/api/v1/menu-items/{itemId}", itemUpdate),
            (HttpMethod.Put, $"/api/v1/menu-items/{itemId}/availability", new { isAvailable = false }),
            (HttpMethod.Post, "/api/v1/tables", new { tableNumber = 2, capacity = 2 }),
            (HttpMethod.Put, $"/api/v1/tables/{tableId}",
                new { tableNumber = 2, capacity = 2, isActive = true, version = "1" }),
        ];

        foreach (var (method, path, body) in writes)
        {
            using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
            using var response = await cashier.SendAsync(request, cancellationToken);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        async Task<HttpClient> SignInAsync(string email, string password)
        {
            var client = factory.CreateClient();
            var login = await ReadAsync(await client.PostAsJsonAsync(
                "/api/v1/auth/login", new { email, password }, cancellationToken));
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());
            return client;
        }

        // El usuario nuevo no tiene contraseña: se define con un token como el del correo de invitación.
        async Task<string> DefinePasswordAsync(string email)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var reset = await scope.ServiceProvider.GetRequiredService<IIdentityService>()
                .CreatePasswordResetAsync(email, cancellationToken);
            Assert.NotNull(reset);

            // Sirve la misma contraseña desechable del administrador.
            using var client = factory.CreateClient();
            var response = await client.PostAsJsonAsync(
                "/api/v1/auth/reset-password",
                new { email, token = reset.Token, newPassword = factory.AdminPassword },
                cancellationToken);
            Assert.True(response.IsSuccessStatusCode);

            return factory.AdminPassword;
        }

        Task<JsonElement> GetAsync(HttpClient client, string path) =>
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
