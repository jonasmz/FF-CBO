using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Integration.Tests;

public class DatabaseTests(BuenaOndaApiFactory factory) : IClassFixture<BuenaOndaApiFactory>
{
    [Fact]
    public async Task Migrations_are_applied_to_PostgreSQL_17()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<BuenaOndaDbContext>().Database;

        var applied = await database.GetAppliedMigrationsAsync(cancellationToken);
        var pending = await database.GetPendingMigrationsAsync(cancellationToken);
        var serverVersion = await database
            .SqlQueryRaw<string>("SELECT current_setting('server_version_num') AS \"Value\"")
            .SingleAsync(cancellationToken);

        Assert.NotEmpty(applied);
        Assert.Empty(pending);
        Assert.StartsWith("17", serverVersion);
    }
}
