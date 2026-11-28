using BuenaOnda.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BuenaOnda.Infrastructure.Persistence;

/// <summary>
/// Reconoce los fallos de la base que son conflictos esperables y los expresa como errores de dominio.
/// </summary>
internal static class PersistenceConflicts
{
    private static readonly DomainError UniqueViolation = DomainError.Conflict(
        "common.unique_violation",
        "Ya existe un registro con esos datos.");

    private static readonly DomainError ConcurrencyConflict = DomainError.Conflict(
        "common.concurrency_conflict",
        "Otra operación modificó los mismos datos. Vuelva a consultarlos e intente de nuevo.");

    public static DomainError? Find(Exception exception)
    {
        // EF Core envuelve la excepción original, a veces en más de un nivel.
        for (var current = exception; current is not null; current = current.InnerException)
        {
            switch (current)
            {
                case DbUpdateConcurrencyException:
                case PostgresException
                {
                    SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected,
                }:
                    return ConcurrencyConflict;

                case PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }:
                    return UniqueViolation;
            }
        }

        return null;
    }
}
