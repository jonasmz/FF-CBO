using BuenaOnda.Application.Audit;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Application.Purchasing;

/// <summary>
/// Eventos de auditoría del módulo de compras.
/// </summary>
public static class PurchasingAudit
{
    public const string SupplierEntity = "supplier";

    public const string SupplierChanged = "purchases.supplier_changed";

    /// <summary>Datos auditables de un proveedor.</summary>
    internal static Dictionary<string, object?> Values(Supplier supplier) => new()
    {
        ["name"] = supplier.Name,
        ["contactName"] = supplier.ContactName,
        ["phone"] = supplier.Phone,
        ["email"] = supplier.Email,
        ["address"] = supplier.Address,
        ["isActive"] = supplier.IsActive,
    };

    /// <summary>Evento sobre un proveedor.</summary>
    internal static AuditEntry OnSupplier(string eventType, long supplierId) =>
        new(eventType, SupplierEntity, supplierId);
}
