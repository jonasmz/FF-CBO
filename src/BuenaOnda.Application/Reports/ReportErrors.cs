using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Reports;

public static class ReportErrors
{
    public static readonly DomainError AdminOnly = DomainError.Forbidden(
        "reports.admin_only",
        "Solo un administrador puede consultar los reportes.");

    public static readonly DomainError InvalidDateRange = DomainError.Validation(
        "reports.invalid_date_range",
        $"La fecha inicial no puede ser posterior a la final y el rango no puede superar {GetSalesReport.MaxDays} días.");

    public static readonly DomainError InvalidStatus = DomainError.Validation(
        "reports.invalid_status",
        "El estado debe ser OPEN, COMPLETED o CANCELLED.");
}
