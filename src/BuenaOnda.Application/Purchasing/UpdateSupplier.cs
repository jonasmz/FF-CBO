using System.Globalization;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Application.Purchasing;

/// <summary>
/// Cambia los datos y el estado de un proveedor.
/// </summary>
public sealed class UpdateSupplier(
    ISupplierRepository suppliers,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<Supplier>> ExecuteAsync(
        long id,
        string name,
        string? contactName,
        string? phone,
        string? email,
        string? address,
        bool isActive,
        string version,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<Supplier>(
            async token =>
            {
                var supplier = await suppliers.FindAsync(id, token);

                if (supplier is null)
                {
                    return PurchasingErrors.SupplierNotFound;
                }

                if (supplier.Version.ToString(CultureInfo.InvariantCulture) != version)
                {
                    return PurchasingErrors.SupplierModified;
                }

                var oldValues = PurchasingAudit.Values(supplier);
                var changed = supplier.Update(
                    name, contactName, phone, email, address, isActive, timeProvider.GetUtcNow());

                if (changed.IsFailure)
                {
                    return changed.Error;
                }

                if (!changed.Value)
                {
                    return supplier;
                }

                audit.Write(PurchasingAudit.OnSupplier(PurchasingAudit.SupplierChanged, id) with
                {
                    OldValues = oldValues,
                    NewValues = PurchasingAudit.Values(supplier),
                });

                // La versión nueva queda asignada en la entidad al guardar.
                return supplier;
            },
            cancellationToken);
}
