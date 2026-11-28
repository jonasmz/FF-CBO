using System.Security.Cryptography;
using BuenaOnda.Infrastructure;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace BuenaOnda.Integration.Tests;

/// <summary>
/// Base de las pruebas de integración: la API completa contra un PostgreSQL 17 desechable,
/// con las migraciones aplicadas.
/// </summary>
public sealed class BuenaOndaApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17").Build();

    public string AdminEmail => "admin@example.test";

    /// <summary>Contraseña desechable del administrador inicial, distinta en cada ejecución.</summary>
    public string AdminPassword { get; } = $"Aa1{Convert.ToHexString(RandomNumberGenerator.GetBytes(12))}";

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();

        await MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }

    // La API necesita el esquema para arrancar: se migra antes de crear el host.
    private async Task MigrateAsync()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("ConnectionStrings:Default", _database.GetConnectionString())])
            .Build();
        await using var services = new ServiceCollection()
            .AddLogging()
            .AddInfrastructure(configuration)
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<BuenaOndaDbContext>().Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Un entorno propio evita cargar los user-secrets de desarrollo.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _database.GetConnectionString());
        // Clave de firma desechable, distinta en cada ejecución.
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
        // Las pruebas no envían correos; la API exige la configuración para arrancar.
        builder.UseSetting("Email:Host", "127.0.0.1");
        builder.UseSetting("Email:Port", "1025");
        builder.UseSetting("Email:From", "pruebas@example.test");
        builder.UseSetting("Auth:PasswordResetUrl", "http://localhost/reset-password");
        builder.UseSetting("Seed:AdminEmail", AdminEmail);
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
    }
}
