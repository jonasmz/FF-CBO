using BuenaOnda.Domain.Administration;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BuenaOnda.Infrastructure.Administration;

/// <summary>
/// Carga al arrancar la configuración del restaurante, si todavía no existe. No modifica la existente.
/// </summary>
internal sealed class RestaurantSettingsSeeder(IServiceScopeFactory scopeFactory, TimeProvider timeProvider)
    : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BuenaOndaDbContext>();

        if (await dbContext.Set<RestaurantSettings>().AnyAsync(cancellationToken))
        {
            return;
        }

        dbContext.Add(RestaurantSettings.CreateDefault(timeProvider.GetUtcNow()));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
