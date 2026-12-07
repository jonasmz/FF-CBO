using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Reports;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Integration.Tests;

public class ReportRangeTests(BuenaOndaApiFactory factory) : IClassFixture<BuenaOndaApiFactory>
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");

    [Fact]
    public void The_range_excludes_the_end_and_without_hours_keeps_whole_days()
    {
        var day = new DateOnly(2026, 12, 1);

        var withHours = ReportRange.Create(new ReportRangeInput(day, new TimeOnly(17, 0), day.AddDays(1), new TimeOnly(2, 0)), Zone).Value;
        var wholeDays = ReportRange.Create(new ReportRangeInput(day, day.AddDays(1)), Zone).Value;

        Assert.Equal(TimeSpan.FromHours(9), withHours.End - withHours.Start);
        Assert.Equal(2, withHours.Days);
        Assert.True(withHours.HasTime);
        Assert.Equal(TimeSpan.FromDays(2), wholeDays.End - wholeDays.Start);
        Assert.False(wholeDays.HasTime);
        // Sin toTime el fin es el inicio del día siguiente a "to".
        var openEnd = ReportRange.Create(new ReportRangeInput(day, new TimeOnly(17, 0), day, null), Zone).Value;
        Assert.Equal(TimeSpan.FromHours(7), openEnd.End - openEnd.Start);
    }

    [Fact]
    public void An_inverted_empty_or_too_long_range_is_invalid()
    {
        var day = new DateOnly(2026, 12, 1);

        Assert.True(ReportRange.Create(new ReportRangeInput(day, new TimeOnly(18, 0), day, new TimeOnly(18, 0)), Zone).IsFailure);
        Assert.True(ReportRange.Create(new ReportRangeInput(day, new TimeOnly(18, 0), day, new TimeOnly(17, 0)), Zone).IsFailure);
        Assert.True(ReportRange.Create(new ReportRangeInput(day.AddDays(1), day), Zone).IsFailure);
        Assert.True(ReportRange.Create(new ReportRangeInput(day, day.AddDays(366)), Zone).IsFailure);
        Assert.True(ReportRange.Create(new ReportRangeInput(day, day.AddDays(365)), Zone).IsSuccess);
    }

    [Fact]
    public void The_previous_period_has_the_same_length_and_ends_where_the_range_starts()
    {
        var day = new DateOnly(2026, 12, 10);
        var withHours = ReportRange.Create(new ReportRangeInput(day, new TimeOnly(17, 0), day.AddDays(1), new TimeOnly(2, 0)), Zone).Value;
        var wholeDays = ReportRange.Create(new ReportRangeInput(day, day.AddDays(2)), Zone).Value;

        var before = withHours.Previous();
        var beforeDays = wholeDays.Previous();

        Assert.Equal(withHours.Start, before.End);
        Assert.Equal(withHours.End - withHours.Start, before.End - before.Start);
        Assert.Equal((day, new TimeOnly(8, 0)), (before.From, before.FromTime));
        Assert.Equal((day, new TimeOnly(17, 0)), (before.To, before.ToTime));
        Assert.Equal((day.AddDays(-3), day.AddDays(-1)), (beforeDays.From, beforeDays.To));
        Assert.Null(beforeDays.FromTime);
    }

    [Fact]
    public async Task Sales_at_2330_and_0030_enter_or_leave_the_range_by_the_hour()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var admin = factory.CreateClient();
        var login = await (await admin.PostAsJsonAsync(
            "/api/v1/auth/login", new { email = factory.AdminEmail, password = factory.AdminPassword }, cancellationToken))
            .Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        admin.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());

        var categoryId = await CreateAsync("/api/v1/categories", new { name = "Comidas" });
        var itemId = await CreateAsync("/api/v1/menu-items", new { categoryId, name = "Hamburguesa", price = 10m });
        var cashId = (await GetAsync("/api/v1/payment-methods")).GetProperty("items").EnumerateArray()
            .First(method => method.GetProperty("affectsCashBalance").GetBoolean()).GetProperty("id").GetInt64();
        await CreateAsync("/api/v1/cash-sessions", new { openingAmount = 0m });
        var late = await CompletedSaleAsync();
        var early = await CompletedSaleAsync();

        // Un día cerrado: una venta a las 23:30 del 10/11 y otra a las 00:30 del 11/11, hora del restaurante.
        var day = new DateOnly(2026, 11, 10);
        await SetCompletedAtAsync(late, day, new TimeOnly(23, 30));
        await SetCompletedAtAsync(early, day.AddDays(1), new TimeOnly(0, 30));

        // Sin horas: cada día completo ve su venta.
        Assert.Equal(1, await CountAsync($"from={day:yyyy-MM-dd}&to={day:yyyy-MM-dd}"));
        Assert.Equal(1, await CountAsync($"from={day.AddDays(1):yyyy-MM-dd}&to={day.AddDays(1):yyyy-MM-dd}"));
        Assert.Equal(2, await CountAsync($"from={day:yyyy-MM-dd}&to={day.AddDays(1):yyyy-MM-dd}"));

        // La jornada que cruza la medianoche trae ambas; el fin es excluyente, así que 00:30 en punto deja fuera la segunda.
        var night = $"from={day:yyyy-MM-dd}&fromTime=17:00&to={day.AddDays(1):yyyy-MM-dd}";
        Assert.Equal(2, await CountAsync($"{night}&toTime=02:00"));
        Assert.Equal(1, await CountAsync($"{night}&toTime=00:30"));
        Assert.Equal(0, await CountAsync($"from={day:yyyy-MM-dd}&fromTime=23:31&to={day:yyyy-MM-dd}"));

        // Con horas los promedios diarios no aplican, y el rango vuelve rotulado.
        var report = await GetAsync($"/api/v1/reports/sales?{night}&toTime=02:00&compare=true");
        Assert.Equal(JsonValueKind.Null, report.GetProperty("totals").GetProperty("averageDailyAmount").ValueKind);
        Assert.Equal(JsonValueKind.Null, report.GetProperty("totals").GetProperty("averageActiveDayAmount").ValueKind);
        Assert.Equal("17:00", report.GetProperty("fromTime").GetString());
        Assert.Equal("02:00", report.GetProperty("toTime").GetString());
        Assert.DoesNotContain(
            report.GetProperty("comparison").GetProperty("indicators").EnumerateArray(),
            i => i.GetProperty("key").GetString()!.StartsWith("average", StringComparison.Ordinal)
                && i.GetProperty("key").GetString()!.EndsWith("DayAmount", StringComparison.Ordinal));

        // Inicio no anterior al fin: 400 con el código del contrato.
        var invalid = await admin.GetAsync(
            $"/api/v1/reports/sales?from={day:yyyy-MM-dd}&fromTime=18:00&to={day:yyyy-MM-dd}&toTime=17:00", cancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Contains("reports.invalid_date_range", await invalid.Content.ReadAsStringAsync(cancellationToken));

        // La exportación nombra el rango con las horas.
        var export = await admin.GetAsync($"/api/v1/reports/overview/export?{night}&toTime=02:00&format=xlsx", cancellationToken);
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        Assert.Contains("2026-11-10_1700_2026-11-11_0200", export.Content.Headers.ContentDisposition!.ToString());

        foreach (var path in new[] { "sales-summary", "sales-payments" })
        {
            var pdf = await admin.GetAsync($"/api/v1/reports/{path}/export?{night}&toTime=02:00&format=pdf", cancellationToken);
            Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
            Assert.Contains("2026-11-10_1700_2026-11-11_0200", pdf.Content.Headers.ContentDisposition!.ToString());
        }

        async Task<int> CountAsync(string query) =>
            (await GetAsync($"/api/v1/reports/sales?{query}")).GetProperty("totals").GetProperty("salesCount").GetInt32();

        async Task<long> CompletedSaleAsync()
        {
            var saleId = await CreateAsync("/api/v1/sales", new { saleType = "DIRECT" });
            (await admin.PostAsJsonAsync($"/api/v1/sales/{saleId}/items", new { menuItemId = itemId, quantity = 1m }, cancellationToken))
                .EnsureSuccessStatusCode();
            (await admin.PostAsJsonAsync($"/api/v1/sales/{saleId}/payments", new { paymentMethodId = cashId, amount = 10m }, cancellationToken))
                .EnsureSuccessStatusCode();
            (await admin.PostAsync($"/api/v1/sales/{saleId}/complete", null, cancellationToken)).EnsureSuccessStatusCode();

            return saleId;
        }

        async Task SetCompletedAtAsync(long saleId, DateOnly date, TimeOnly time)
        {
            var local = date.ToDateTime(time);
            var instant = new DateTimeOffset(local, Zone.GetUtcOffset(local)).ToUniversalTime();
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BuenaOndaDbContext>();

            await db.Database.ExecuteSqlAsync($"UPDATE sales SET completed_at = {instant} WHERE id = {saleId}", cancellationToken);
        }

        async Task<long> CreateAsync(string path, object body)
        {
            var response = await admin.PostAsJsonAsync(path, body, cancellationToken);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            return (await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken)).GetProperty("id").GetInt64();
        }

        Task<JsonElement> GetAsync(string path) => admin.GetFromJsonAsync<JsonElement>(path, cancellationToken);
    }
}
