using BuenaOnda.Domain.Cash;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BuenaOnda.Infrastructure.Cash;

/// <summary>
/// Carga al arrancar los medios de pago iniciales, si no hay ninguno. No modifica los existentes.
/// </summary>
internal sealed class PaymentMethodSeeder(IServiceScopeFactory scopeFactory, TimeProvider timeProvider)
    : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BuenaOndaDbContext>();

        // Se mira la tabla entera y no cada código: un medio renombrado no vuelve a crearse.
        if (await dbContext.Set<PaymentMethod>().AnyAsync(cancellationToken))
        {
            return;
        }

        dbContext.AddRange(PaymentMethod.CreateDefaults(timeProvider.GetUtcNow()));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
