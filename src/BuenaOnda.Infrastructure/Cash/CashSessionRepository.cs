using BuenaOnda.Application.Cash;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Cash;

internal sealed class CashSessionRepository(BuenaOndaDbContext dbContext) : ICashSessionRepository
{
    public async Task<Page<CashRegisterSession>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<CashRegisterSession>().AsNoTracking();

        var total = await query.CountAsync(cancellationToken);
        var sessions = await query
            .OrderByDescending(session => session.OpenedAt)
            .ThenByDescending(session => session.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new Page<CashRegisterSession>(sessions, total);
    }

    public Task<CashRegisterSession?> FindOpenAsync(CancellationToken cancellationToken = default) =>
        dbContext.Set<CashRegisterSession>()
            .SingleOrDefaultAsync(session => session.Status == CashSessionStatus.Open, cancellationToken);

    public Task<CashRegisterSession?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<CashRegisterSession>().SingleOrDefaultAsync(session => session.Id == id, cancellationToken);

    public async Task<CashRegisterSession?> LockAsync(long id, CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("La caja solo se escribe dentro de una transacción.");
        }

        await dbContext.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM cash_register_sessions WHERE id = {id} FOR NO KEY UPDATE",
            cancellationToken);

        // Lo leído antes del bloqueo puede estar desactualizado.
        var stale = dbContext.ChangeTracker.Entries<CashRegisterSession>()
            .SingleOrDefault(entry => entry.State == EntityState.Unchanged && entry.Entity.Id == id);

        if (stale is not null)
        {
            await stale.ReloadAsync(cancellationToken);
        }

        return await FindAsync(id, cancellationToken);
    }

    public async Task AddAsync(CashRegisterSession session, CancellationToken cancellationToken = default)
    {
        dbContext.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
