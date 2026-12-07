using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Reports;

/// <summary>Rango pedido a un reporte: fechas del restaurante y, opcionalmente, hora de inicio y de fin (RN-11-24).</summary>
public readonly record struct ReportRangeInput(DateOnly From, TimeOnly? FromTime, DateOnly To, TimeOnly? ToTime)
{
    public ReportRangeInput(DateOnly from, DateOnly to)
        : this(from, null, to, null)
    {
    }
}

/// <summary>
/// Rango <c>[inicio, fin)</c> de un reporte como instantes UTC (RN-11-25 a RN-11-28). Sin horas son días completos del
/// restaurante, ambos extremos incluidos; con horas, el fin queda excluido.
/// </summary>
public sealed record ReportRange
{
    private ReportRange(DateOnly from, TimeOnly? fromTime, DateOnly to, TimeOnly? toTime, DateTimeOffset start, DateTimeOffset end, TimeZoneInfo zone)
    {
        From = from;
        FromTime = fromTime;
        To = to;
        ToTime = toTime;
        Start = start;
        End = end;
        Zone = zone;
    }

    public DateOnly From { get; }

    public TimeOnly? FromTime { get; }

    public DateOnly To { get; }

    public TimeOnly? ToTime { get; }

    /// <summary>Instante de inicio, incluido.</summary>
    public DateTimeOffset Start { get; }

    /// <summary>Instante de fin, excluido.</summary>
    public DateTimeOffset End { get; }

    private TimeZoneInfo Zone { get; }

    /// <summary>Con hora de inicio o de fin (RN-11-30).</summary>
    public bool HasTime => FromTime is not null || ToTime is not null;

    /// <summary>Días del restaurante que toca el rango, el primero y el último posiblemente parciales.</summary>
    public int Days => LocalDate(End.AddTicks(-1)).DayNumber - LocalDate(Start).DayNumber + 1;

    /// <summary>Primer día del rango, en la zona del restaurante.</summary>
    public DateOnly FirstDay => LocalDate(Start);

    /// <summary>Rango válido o <see cref="ReportErrors.InvalidDateRange"/> (RN-11-26).</summary>
    public static Result<ReportRange> Create(ReportRangeInput input, TimeZoneInfo zone)
    {
        var start = ToInstant(input.From, input.FromTime ?? TimeOnly.MinValue, zone);
        var end = input.ToTime is { } toTime
            ? ToInstant(input.To, toTime, zone)
            : ToInstant(input.To.AddDays(1), TimeOnly.MinValue, zone);

        if (start >= end || !WithinLimit(input, start, end))
        {
            return ReportErrors.InvalidDateRange;
        }

        return new ReportRange(input.From, input.FromTime, input.To, input.ToTime, start, end, zone);
    }

    /// <summary>
    /// Período anterior de igual extensión (RN-11-28): sin horas, los días calendario inmediatamente previos; con horas,
    /// <c>[inicio − duración, inicio)</c>.
    /// </summary>
    public ReportRange Previous()
    {
        if (!HasTime)
        {
            var days = To.DayNumber - From.DayNumber + 1;
            var from = From.AddDays(-days);
            var to = From.AddDays(-1);

            return new ReportRange(
                from, null, to, null, ToInstant(from, TimeOnly.MinValue, Zone), Start, Zone);
        }

        var previousStart = Start - (End - Start);
        var startLocal = TimeZoneInfo.ConvertTime(previousStart, Zone);
        var endLocal = TimeZoneInfo.ConvertTime(Start, Zone);

        return new ReportRange(
            DateOnly.FromDateTime(startLocal.DateTime), TimeOnly.FromDateTime(startLocal.DateTime),
            DateOnly.FromDateTime(endLocal.DateTime), TimeOnly.FromDateTime(endLocal.DateTime),
            previousStart, Start, Zone);
    }

    /// <summary>Hora <c>HH:mm</c> o null, tal como viaja en los parámetros.</summary>
    public static string? Format(TimeOnly? time) => time?.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);

    private static bool WithinLimit(ReportRangeInput input, DateTimeOffset start, DateTimeOffset end)
    {
        var hasTime = input.FromTime is not null || input.ToTime is not null;

        return hasTime
            ? end - start <= TimeSpan.FromDays(GetSalesReport.MaxDays)
            : input.To.DayNumber - input.From.DayNumber + 1 <= GetSalesReport.MaxDays;
    }

    /// <summary>Hora local del restaurante como instante UTC; una hora inexistente o repetida usa el desfase estándar (RN-11-31).</summary>
    private static DateTimeOffset ToInstant(DateOnly date, TimeOnly time, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(time);

        return new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
    }

    private DateOnly LocalDate(DateTimeOffset instant) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Zone).DateTime);
}
