using System.Globalization;

namespace BuenaOnda.Api.Reports;

/// <summary>Rótulos del rango de un reporte, con fecha y hora cuando lo lleva (RN-11-32).</summary>
internal static class ReportLabels
{
    /// <summary><c>01/12/2026 17:00 a 02/12/2026 02:00</c>; sin hora, solo las fechas. Una fecha sin hora es el día completo.</summary>
    public static string Range(DateOnly from, string? fromTime, DateOnly to, string? toTime) =>
        $"{Stamp(from, fromTime)} a {Stamp(to, toTime)}";

    /// <summary>Parte del nombre del archivo: <c>2026-12-01_1700_2026-12-02_0200</c>; sin hora, <c>2026-12-01_2026-12-02</c>.</summary>
    public static string FileRange(DateOnly from, TimeOnly? fromTime, DateOnly to, TimeOnly? toTime) =>
        $"{from:yyyy-MM-dd}{Compact(fromTime)}_{to:yyyy-MM-dd}{Compact(toTime)}";

    /// <summary>Fecha y hora como instante para una celda, o solo la fecha.</summary>
    public static (DateTime Value, Rendering.ColumnKind Kind) Cell(DateOnly date, string? time) =>
        time is not null && TimeOnly.TryParseExact(time, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? (date.ToDateTime(parsed), Rendering.ColumnKind.DateTime)
            : (date.ToDateTime(TimeOnly.MinValue), Rendering.ColumnKind.Date);

    private static string Stamp(DateOnly date, string? time) =>
        date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + (time is null ? "" : $" {time}");

    private static string Compact(TimeOnly? time) =>
        time is { } value ? "_" + value.ToString("HHmm", CultureInfo.InvariantCulture) : "";
}
