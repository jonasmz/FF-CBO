using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Integration.Tests;

public class AuditTests(BuenaOndaApiFactory factory) : IClassFixture<BuenaOndaApiFactory>
{
    [Fact]
    public async Task Event_is_saved_only_if_its_transaction_is_committed()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        await RecordAsync("tests.committed", Result.Success());
        await RecordAsync("tests.rolled_back", IdentityErrors.InvalidCredentials);

        await using var scope = factory.Services.CreateAsyncScope();
        var saved = await scope.ServiceProvider.GetRequiredService<BuenaOndaDbContext>().Database
            .SqlQueryRaw<string>(
                """
                SELECT concat_ws(' ', event_type, actor_type, new_values ->> 'isActive') AS "Value"
                FROM audit_events
                WHERE entity_type = 'audit_test' AND operation_id IS NOT NULL
                """)
            .ToListAsync(cancellationToken);

        Assert.Equal(["tests.committed SYSTEM true"], saved);

        async Task RecordAsync(string eventType, Result outcome)
        {
            await using var operation = factory.Services.CreateAsyncScope();
            var services = operation.ServiceProvider;

            await services.GetRequiredService<IUnitOfWork>().ExecuteAsync(
                async Task<Result> (token) =>
                {
                    services.GetRequiredService<IAuditWriter>().Write(new AuditEntry(eventType, "audit_test")
                    {
                        NewValues = new Dictionary<string, object?> { ["IsActive"] = true },
                    });
                    // Aunque el evento ya se haya enviado a la base, un fallo debe revertirlo.
                    await services.GetRequiredService<BuenaOndaDbContext>().SaveChangesAsync(token);
                    return outcome;
                },
                cancellationToken);
        }
    }
}
