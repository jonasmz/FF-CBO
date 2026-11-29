using BuenaOnda.Application.Cash;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Sales;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Cash;

internal sealed class PaymentMethodRepository(BuenaOndaDbContext dbContext) : IPaymentMethodRepository
{
    public async Task<Page<PaymentMethod>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<PaymentMethod>().AsNoTracking();

        var total = await query.CountAsync(cancellationToken);
        var methods = await query
            .OrderBy(method => method.Name)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new Page<PaymentMethod>(methods, total);
    }

    public Task<PaymentMethod?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<PaymentMethod>().SingleOrDefaultAsync(method => method.Id == id, cancellationToken);

    public Task<PaymentMethod?> LockAsync(long id, CancellationToken cancellationToken = default) =>
        FindLockedAsync(
            $"SELECT 1 FROM payment_methods WHERE id = {id} FOR NO KEY UPDATE", id, cancellationToken);

    // Compartido: los cobros con un mismo medio no se esperan entre sí.
    public Task<PaymentMethod?> FindForUseAsync(long id, CancellationToken cancellationToken = default) =>
        FindLockedAsync($"SELECT 1 FROM payment_methods WHERE id = {id} FOR SHARE", id, cancellationToken);

    public async Task<bool> IsUsedAsync(long id, CancellationToken cancellationToken = default) =>
        await dbContext.Set<Payment>().AnyAsync(payment => payment.PaymentMethodId == id, cancellationToken)
        || await dbContext.Set<RefundPayment>()
            .AnyAsync(payment => payment.PaymentMethodId == id, cancellationToken);

    public Task<bool> IsCodeTakenAsync(
        string code,
        long? exceptId = null,
        CancellationToken cancellationToken = default) =>
        dbContext.Set<PaymentMethod>().AnyAsync(
            method => method.Code == code && method.Id != exceptId,
            cancellationToken);

    public Task<bool> IsNameTakenAsync(
        string name,
        long? exceptId = null,
        CancellationToken cancellationToken = default) =>
        dbContext.Set<PaymentMethod>().AnyAsync(
            method => method.Name == name && method.Id != exceptId,
            cancellationToken);

    public async Task AddAsync(PaymentMethod method, CancellationToken cancellationToken = default)
    {
        dbContext.Add(method);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<PaymentMethod?> FindLockedAsync(
        FormattableString rowLock,
        long id,
        CancellationToken cancellationToken)
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Un medio de pago solo se bloquea dentro de una transacción.");
        }

        // El bloqueo va aparte: SELECT * no trae la columna xmin que usa la versión.
        await dbContext.Database.ExecuteSqlAsync(rowLock, cancellationToken);

        // Consulta posterior al bloqueo: ve lo que confirmaron las transacciones anteriores.
        return await FindAsync(id, cancellationToken);
    }
}
