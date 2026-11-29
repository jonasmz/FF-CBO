using BuenaOnda.Application.Cash;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Cash;

internal sealed class CashLedger(BuenaOndaDbContext dbContext) : ICashLedger
{
    public async Task AddAsync(CashEntry entry, CancellationToken cancellationToken = default)
    {
        dbContext.Add(entry);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Page<CashEntry>> ListAsync(
        long sessionId,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<CashEntry>()
            .AsNoTracking()
            .Where(entry => entry.CashRegisterSessionId == sessionId);

        var total = await query.CountAsync(cancellationToken);
        var entries = await query
            .OrderByDescending(entry => entry.OccurredAt)
            .ThenByDescending(entry => entry.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new Page<CashEntry>(entries, total);
    }
}
