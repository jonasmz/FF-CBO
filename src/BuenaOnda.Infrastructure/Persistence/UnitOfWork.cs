using BuenaOnda.Application.Common;

namespace BuenaOnda.Infrastructure.Persistence;

internal sealed class UnitOfWork(BuenaOndaDbContext dbContext) : IUnitOfWork
{
    public async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        // Si no se llega a confirmar, liberar la transacción la revierte.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var result = await operation(cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            // Evita que un guardado posterior en el mismo ámbito persista cambios revertidos.
            dbContext.ChangeTracker.Clear();
            throw;
        }
    }
}
