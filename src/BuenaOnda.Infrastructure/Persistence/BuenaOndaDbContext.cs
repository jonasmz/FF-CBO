using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Persistence;

/// <summary>
/// Contexto único de la aplicación, para que identidad y negocio compartan transacción.
/// </summary>
public sealed class BuenaOndaDbContext(DbContextOptions<BuenaOndaDbContext> options) : DbContext(options);
