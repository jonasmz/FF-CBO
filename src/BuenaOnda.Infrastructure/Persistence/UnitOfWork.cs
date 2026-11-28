using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using Microsoft.Extensions.Logging;

namespace BuenaOnda.Infrastructure.Persistence;

internal sealed class UnitOfWork(BuenaOndaDbContext dbContext, ILogger<UnitOfWork> logger) : IUnitOfWork
{
    public Task<Result<T>> ExecuteAsync<T>(
        Func<CancellationToken, Task<Result<T>>> operation,
        CancellationToken cancellationToken = default)
        where T : notnull =>
        ExecuteAsync(operation, static _ => false, cancellationToken);

    public async Task<Result<T>> ExecuteAsync<T>(
        Func<CancellationToken, Task<Result<T>>> operation,
        Func<DomainError, bool> commitFailureWhen,
        CancellationToken cancellationToken = default)
        where T : notnull
    {
        // Si no se llega a confirmar, liberar la transacción la revierte.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var result = await operation(cancellationToken);

            if (result.IsFailure && !commitFailureWhen(result.Error))
            {
                await transaction.RollbackAsync(cancellationToken);
                DiscardTrackedChanges();
                return result;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (Exception exception) when (PersistenceConflicts.Find(exception) is not null)
        {
            DiscardTrackedChanges();
            var conflict = PersistenceConflicts.Find(exception)!;
            logger.LogWarning(exception, "Transacción revertida por un conflicto: {ErrorCode}", conflict.Code);
            return conflict;
        }
        catch
        {
            DiscardTrackedChanges();
            throw;
        }
    }

    // Evita que un guardado posterior en el mismo ámbito persista cambios revertidos.
    private void DiscardTrackedChanges() => dbContext.ChangeTracker.Clear();
}
