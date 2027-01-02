using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SahneBilet.Infrastructure.Persistence;

namespace SahneBilet.Migrations.Postgres;

/// <summary>
/// Neon / PostgreSQL için çevrimdışı EF Core migration üretim fabrikası.
/// </summary>
public sealed class PostgresDesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var connectionString = Environment.GetEnvironmentVariable("SAHNEBILET_POSTGRES_DESIGN_CONN")
            ?? "Host=localhost;Port=5432;Database=sahnebilet_design;Username=postgres;Password=design_only";

        optionsBuilder.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsAssembly("SahneBilet.Migrations.Postgres"));

        return new AppDbContext(optionsBuilder.Options);
    }
}
