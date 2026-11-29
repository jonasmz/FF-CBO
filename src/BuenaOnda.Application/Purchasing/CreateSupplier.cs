using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Application.Purchasing;

/// <summary>
/// Da de alta un proveedor.
/// </summary>
public sealed class CreateSupplier(
    ISupplierRepository suppliers,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<Supplier>> ExecuteAsync(
        string name,
        string? contactName,
        string? phone,
        string? email,
        string? address,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<Supplier>(
            async token =>
            {
                var created = Supplier.Create(
                    name, contactName, phone, email, address, timeProvider.GetUtcNow());

                if (created.IsFailure)
                {
                    return created;
                }

                var supplier = created.Value;

                await suppliers.AddAsync(supplier, token);
                audit.Write(PurchasingAudit.OnSupplier(PurchasingAudit.SupplierChanged, supplier.Id) with
                {
                    NewValues = PurchasingAudit.Values(supplier),
                });

                return supplier;
            },
            cancellationToken);
}
