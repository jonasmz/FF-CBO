using BuenaOnda.Application.Administration;
using BuenaOnda.Domain.Administration;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Administration;

internal sealed class RestaurantSettingsRepository(BuenaOndaDbContext dbContext) : IRestaurantSettingsRepository
{
    public Task<RestaurantSettings> GetAsync(CancellationToken cancellationToken = default) =>
        dbContext.Set<RestaurantSettings>().SingleAsync(cancellationToken);
}
