using System.Collections.Concurrent;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Limita los correos de recuperación a uno por cuenta cada <see cref="Interval"/>. Vive en memoria: con un solo
/// servidor alcanza, y al reiniciar se olvida. Solo se anotan cuentas existentes, así que no crece sin límite.
/// </summary>
public sealed class PasswordResetThrottle(TimeProvider timeProvider)
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    private readonly ConcurrentDictionary<string, DateTimeOffset> _sent = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Si se puede enviar ahora; en ese caso, anota el envío.</summary>
    public bool TryAcquire(string email)
    {
        var now = timeProvider.GetUtcNow();

        while (true)
        {
            if (_sent.TryAdd(email, now))
            {
                return true;
            }

            if (!_sent.TryGetValue(email, out var last))
            {
                continue;
            }

            if (now - last < Interval)
            {
                return false;
            }

            if (_sent.TryUpdate(email, now, last))
            {
                return true;
            }
        }
    }
}
