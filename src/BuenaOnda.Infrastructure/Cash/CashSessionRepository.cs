using BuenaOnda.Application.Cash;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Cash;

internal sealed class CashSessionRepository(BuenaOndaDbContext dbContext) : ICashSessionRepository
{
    public Task<CashRegisterSession?> FindOpenAsync(CancellationToken cancellationToken = default) =>
        dbContext.Set<CashRegisterSession>()
            .SingleOrDefaultAsync(session => session.Status == CashSessionStatus.Open, cancellationToken);

    public async Task AddAsync(CashRegisterSession session, CancellationToken cancellationToken = default)
    {
        dbContext.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
