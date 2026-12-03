using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Audit;

public static class AuditErrors
{
    public static readonly DomainError EventNotFound = DomainError.NotFound(
        "audit.event_not_found",
        "El evento de auditoría no existe.");

    public static readonly DomainError ReferenceIncomplete = DomainError.Validation(
        "audit.reference_incomplete",
        "Para filtrar por referencias, indique el tipo y el identificador de la entidad.");

    public static readonly DomainError EntityTypeRequired = DomainError.Validation(
        "audit.entity_type_required",
        "Para filtrar por el identificador de una entidad, indique también su tipo.");

    public static readonly DomainError InvalidDateRange = DomainError.Validation(
        "audit.invalid_date_range",
        "La fecha inicial debe ser anterior a la final.");
}
