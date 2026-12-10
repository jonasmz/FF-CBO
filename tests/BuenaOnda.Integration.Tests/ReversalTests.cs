using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace BuenaOnda.Integration.Tests;

public class ReversalTests(BuenaOndaApiFactory factory) : IClassFixture<BuenaOndaApiFactory>
{
    [Fact]
    public async Task A_day_with_reversals_balances_the_cash_and_the_sales_result()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var admin = factory.CreateClient();
        var login = await ReadAsync(await admin.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = factory.AdminEmail, password = factory.AdminPassword },
            cancellationToken));
        admin.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());

        var categoryId = await CreateAsync("/api/v1/categories", new { name = "Comidas" });
        var burgerId = await CreateAsync(
            "/api/v1/menu-items", new { categoryId, name = "Hamburguesa", price = 10m });
        var breadId = await CreateAsync(
            "/api/v1/ingredients", new { name = "Pan", baseUnit = "u", unitPrice = 0.5m });
        await ReadAsync(await admin.PutAsJsonAsync(
            $"/api/v1/menu-items/{burgerId}/recipe",
            new { items = new[] { new { ingredientId = breadId, quantityRequired = 1m } } },
            cancellationToken));
        var methods = (await GetAsync("/api/v1/payment-methods"))
            .GetProperty("items").EnumerateArray().ToList();
        var cashId = methods.First(method => method.GetProperty("affectsCashBalance").GetBoolean())
            .GetProperty("id").GetInt64();
        var cardId = methods.First(method => !method.GetProperty("affectsCashBalance").GetBoolean())
            .GetProperty("id").GetInt64();

        var sessionId = await CreateAsync("/api/v1/cash-sessions", new { openingAmount = 1000m });
        var movementsPath = $"/api/v1/cash-sessions/{sessionId}/movements";
        await ReadAsync(
            await PostAsync(movementsPath, new { entryType = "CASH_IN", amount = 500m, description = "Cambio" }),
            HttpStatusCode.Created);
        await ReadAsync(
            await PostAsync(movementsPath, new { entryType = "CASH_OUT", amount = 200m, description = "Retiro" }),
            HttpStatusCode.Created);

        // Cinco unidades por 50: antes de completar se anula una con reposición y otra es cortesía.
        var saleId = await CreateAsync("/api/v1/sales", new { saleType = "DIRECT" });
        var salePath = $"/api/v1/sales/{saleId}";
        var sale = await ReadAsync(
            await PostAsync($"{salePath}/items", new { menuItemId = burgerId, quantity = 5m }));
        var itemId = sale.GetProperty("items")[0].GetProperty("id").GetInt64();
        await ConfirmAdjustmentAsync("PRODUCT_VOID", restock: true);
        await ConfirmAdjustmentAsync("COURTESY", restock: false);
        await ReadAsync(await PostAsync($"{salePath}/payments", new { paymentMethodId = cashId, amount = 20m }));
        await ReadAsync(await PostAsync($"{salePath}/payments", new { paymentMethodId = cardId, amount = 10m }));
        await ReadAsync(await admin.PostAsync($"{salePath}/complete", null, cancellationToken));

        // Se reintegra una unidad: 4 en efectivo y 6 por tarjeta.
        var refundId = await CreateAsync(
            $"{salePath}/refunds",
            new
            {
                reason = "Frío",
                items = new[] { new { saleItemId = itemId, quantity = 1m, unitAmount = 10m, restock = true } },
            });
        await ReadAsync(await PostAsync(
            $"/api/v1/refunds/{refundId}/confirm",
            new
            {
                payments = new[]
                {
                    new { paymentMethodId = cashId, amount = 4m },
                    new { paymentMethodId = cardId, amount = 6m },
                },
            }));

        var summary = await GetAsync($"/api/v1/cash-sessions/{sessionId}/summary");

        // Efectivo: 1000 + 20 − 4 + 500 − 200.
        AssertAmounts(
            summary.GetProperty("cash"),
            ("openingAmount", 1000m),
            ("paymentsAmount", 20m),
            ("refundsAmount", 4m),
            ("manualNetAmount", 300m),
            ("expectedAmount", 1316m));
        AssertAmounts(
            summary.GetProperty("manualMovements"),
            ("cashInAmount", 500m),
            ("cashOutAmount", -200m),
            ("netAmount", 300m));
        AssertAmounts(
            summary.GetProperty("salesResult"),
            ("salesAmount", 50m),
            ("productVoidsAmount", -10m),
            ("courtesiesAmount", -10m),
            ("refundsAmount", -10m),
            ("netAmount", 20m));
        Assert.Equal(
            [(cashId, 20m, 4m, 16m), (cardId, 10m, 6m, 4m)],
            summary.GetProperty("paymentMethods").EnumerateArray()
                .Select(method => (
                    method.GetProperty("paymentMethodId").GetInt64(),
                    method.GetProperty("paymentsAmount").GetDecimal(),
                    method.GetProperty("refundsAmount").GetDecimal(),
                    method.GetProperty("netAmount").GetDecimal()))
                .OrderByDescending(method => method.Item2));

        // Se consumieron cuatro panes y volvió el del reintegro.
        Assert.Equal(
            -3m,
            (await GetAsync($"/api/v1/ingredients/{breadId}")).GetProperty("stockQuantity").GetDecimal());

        // Reporte de ventas del período (el rango cubre cualquier zona horaria): 50 vendidos, 10 anulados,
        // 10 de cortesía y 10 reintegrados.
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var reportQuery = $"from={today.AddDays(-1):yyyy-MM-dd}&to={today.AddDays(1):yyyy-MM-dd}";
        var report = (await GetAsync($"/api/v1/reports/sales?{reportQuery}")).GetProperty("totals");
        AssertAmounts(
            report,
            ("salesCount", 1m),
            ("totalAmount", 50m),
            ("voidAmount", 10m),
            ("courtesyAmount", 10m),
            ("refundAmount", 10m),
            ("netSalesAmount", 30m),
            ("averageTicketAmount", 30m));
        var detailed = await GetAsync($"/api/v1/reports/sales?{reportQuery}&compare=true");
        var breakdowns = detailed.GetProperty("breakdowns");
        foreach (var name in new[] { "bySaleType", "byEmployee", "byPaymentMethod", "byHour", "byWeekday" })
        {
            Assert.Equal(30m, breakdowns.GetProperty(name).EnumerateArray().Sum(l => l.GetProperty("netAmount").GetDecimal()));
        }

        var net = detailed.GetProperty("comparison").GetProperty("indicators").EnumerateArray()
            .Single(i => i.GetProperty("key").GetString() == "netSalesAmount");
        Assert.Equal(30m, net.GetProperty("current").GetDecimal());
        Assert.Equal(0m, net.GetProperty("previous").GetDecimal());
        Assert.Equal(JsonValueKind.Null, net.GetProperty("deltaPercent").ValueKind);
        var topProduct = (await GetAsync($"/api/v1/reports/sales?{reportQuery}"))
            .GetProperty("topProducts")[0];
        Assert.Equal("Hamburguesa", topProduct.GetProperty("name").GetString());
        Assert.Equal(4m, topProduct.GetProperty("quantity").GetDecimal());
        var export = await admin.GetAsync($"/api/v1/reports/sales/export?{reportQuery}", cancellationToken);
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        Assert.Equal("PK", System.Text.Encoding.ASCII.GetString(
            (await export.Content.ReadAsByteArrayAsync(cancellationToken))[..2]));

        // Cobros y deuda: la primera venta quedó saldada (50 − 20 de ajustes − 30 cobrados); se cobró 30 y se
        // devolvieron 10. Una segunda venta de 10 con 4 cobrados deja 6 de deuda, que el filtro también ve.
        var debtSaleId = await CreateAsync("/api/v1/sales", new { saleType = "DIRECT" });
        await ReadAsync(await PostAsync(
            $"/api/v1/sales/{debtSaleId}/items", new { menuItemId = burgerId, quantity = 1m }));
        await ReadAsync(await PostAsync(
            $"/api/v1/sales/{debtSaleId}/payments", new { paymentMethodId = cardId, amount = 4m }));
        await ReadAsync(await admin.PostAsync($"/api/v1/sales/{debtSaleId}/complete", null, cancellationToken));

        var collections = await GetAsync($"/api/v1/reports/collections?{reportQuery}");
        AssertAmounts(
            collections.GetProperty("collected"),
            ("paidAmount", 34m),
            ("refundedAmount", 10m),
            ("netAmount", 24m));
        Assert.Equal(24m, collections.GetProperty("byPaymentMethod").EnumerateArray()
            .Sum(m => m.GetProperty("netAmount").GetDecimal()));
        Assert.Equal(24m, collections.GetProperty("byDay").EnumerateArray()
            .Sum(d => d.GetProperty("netAmount").GetDecimal()));
        var debt = collections.GetProperty("debt");
        AssertAmounts(debt, ("openCount", 1m), ("openAmount", 6m), ("generatedAmount", 6m));
        Assert.Equal(6m, debt.GetProperty("byAge")[0].GetProperty("amount").GetDecimal());
        Assert.Equal(6m, debt.GetProperty("byEmployee")[0].GetProperty("amount").GetDecimal());
        var debtSales = (await GetAsync("/api/v1/sales?withDebt=true")).GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(debtSaleId, Assert.Single(debtSales).GetProperty("id").GetInt64());
        Assert.Equal(6m, debtSales[0].GetProperty("balanceAmount").GetDecimal());

        // Ventas y cobros: cada venta trae sus cobros y la suma coincide con lo cobrado del reporte de cobros.
        var salesPayments = await GetAsync($"/api/v1/reports/sales-payments?{reportQuery}");
        var entries = salesPayments.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(2, salesPayments.GetProperty("total").GetInt32());
        Assert.Equal(
            [debtSaleId, saleId],
            entries.Select(e => e.GetProperty("id").GetInt64()));
        Assert.Equal(
            [1, 2],
            entries.Select(e => e.GetProperty("payments").GetArrayLength()));
        Assert.Equal(34m, entries.Sum(e => e.GetProperty("payments").EnumerateArray()
            .Sum(p => p.GetProperty("amount").GetDecimal())));
        Assert.Equal(10m, entries[1].GetProperty("refundedAmount").GetDecimal());
        Assert.Equal(6m, entries[0].GetProperty("balanceAmount").GetDecimal());
        Assert.True(entries[0].GetProperty("hasDebt").GetBoolean());
        Assert.False(entries[1].GetProperty("hasDebt").GetBoolean());
        var onlyDebt = await GetAsync($"/api/v1/reports/sales-payments?{reportQuery}&withDebt=true");
        Assert.Equal(debtSaleId, Assert.Single(onlyDebt.GetProperty("items").EnumerateArray())
            .GetProperty("id").GetInt64());
        var byCash = await GetAsync($"/api/v1/reports/sales-payments?{reportQuery}&paymentMethodId={cashId}&status=completed");
        Assert.Equal(saleId, Assert.Single(byCash.GetProperty("items").EnumerateArray())
            .GetProperty("id").GetInt64());

        var closed = await ReadAsync(
            await PostAsync($"/api/v1/cash-sessions/{sessionId}/close", new { countedAmount = 1316m }));
        Assert.Equal(1316m, closed.GetProperty("expectedClosingAmount").GetDecimal());
        Assert.Equal(0m, closed.GetProperty("differenceAmount").GetDecimal());

        // Caja: la sesión cerrada y sus movimientos manuales coinciden con el resumen de la sesión.
        var cashReport = await GetAsync($"/api/v1/reports/cash?{reportQuery}");
        var cashSession = Assert.Single(cashReport.GetProperty("sessions").EnumerateArray());
        Assert.Equal(sessionId, cashSession.GetProperty("id").GetInt64());
        Assert.Equal(1316m, cashSession.GetProperty("expectedClosingAmount").GetDecimal());
        Assert.Equal(0m, cashSession.GetProperty("differenceAmount").GetDecimal());
        Assert.Equal(0m, cashReport.GetProperty("shortageAmount").GetDecimal());
        var manual = Assert.Single(cashReport.GetProperty("manualMovements").EnumerateArray());
        Assert.Equal(500m, manual.GetProperty("cashInAmount").GetDecimal());
        Assert.Equal(200m, manual.GetProperty("cashOutAmount").GetDecimal());
        var purchases = await GetAsync($"/api/v1/reports/purchases?{reportQuery}");
        Assert.Equal(0, purchases.GetProperty("orderCount").GetInt32());

        // Exportación Excel: los cuatro libros son un .xlsx, el formato inválido da 400, y cada descarga se audita.
        foreach (var path in new[]
        {
            $"/api/v1/reports/overview/export?{reportQuery}&format=xlsx",
            $"/api/v1/reports/sales-summary/export?{reportQuery}&format=xlsx",
            $"/api/v1/reports/sales-payments/export?{reportQuery}&format=xlsx&withDebt=true",
            "/api/v1/reports/debts/export?format=xlsx",
        })
        {
            var file = await admin.GetAsync(path, cancellationToken);
            Assert.Equal(HttpStatusCode.OK, file.StatusCode);
            using var book = new MemoryStream(await file.Content.ReadAsByteArrayAsync(cancellationToken));
            using var package = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Open(book, false);
            var errors = new DocumentFormat.OpenXml.Validation.OpenXmlValidator().Validate(package, cancellationToken).ToList();
            Assert.True(errors.Count == 0, string.Join("; ", errors.Take(5).Select(e => $"{e.Path?.XPath}: {e.Description}")));
        }

        // Los mismos cuatro informes en PDF: archivo PDF con varias páginas posibles y tipo de contenido correcto.
        foreach (var path in new[]
        {
            $"/api/v1/reports/overview/export?{reportQuery}&format=pdf",
            $"/api/v1/reports/sales-summary/export?{reportQuery}&format=pdf",
            $"/api/v1/reports/sales-payments/export?{reportQuery}&format=pdf&withDebt=true",
            "/api/v1/reports/debts/export?format=pdf",
        })
        {
            var file = await admin.GetAsync(path, cancellationToken);
            Assert.Equal(HttpStatusCode.OK, file.StatusCode);
            Assert.Equal("application/pdf", file.Content.Headers.ContentType?.MediaType);
            var bytes = await file.Content.ReadAsByteArrayAsync(cancellationToken);
            Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(bytes, 0, 5));
        }

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await admin.GetAsync($"/api/v1/reports/overview/export?{reportQuery}&format=csv", cancellationToken)).StatusCode);
        Assert.Equal(
            8,
            (await GetAsync("/api/v1/audit-events?eventType=reports.exported")).GetProperty("items").GetArrayLength());

        async Task ConfirmAdjustmentAsync(string adjustmentType, bool restock)
        {
            var adjustmentId = await CreateAsync(
                $"/api/v1/sales/{saleId}/adjustments",
                new { adjustmentType, saleItemId = itemId, quantity = 1m, restock, reason = "Error" });
            await ReadAsync(await admin.PostAsync(
                $"/api/v1/adjustments/{adjustmentId}/confirm", null, cancellationToken));
        }

        static void AssertAmounts(JsonElement element, params (string Name, decimal Amount)[] expected) =>
            Assert.Equal(
                expected,
                expected.Select(amount => (amount.Name, element.GetProperty(amount.Name).GetDecimal())));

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
    }
}
