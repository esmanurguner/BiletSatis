using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SahneBilet.Infrastructure.Persistence;

/// <summary>
/// EF Core migration komutları (dotnet ef) için tasarım zamanı DbContext üreticisi.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var connectionString = Environment.GetEnvironmentVariable("SAHNEBILET_DESIGN_CONN")
            ?? "Data Source=sahnebilet_design.db";

        optionsBuilder.UseSqlite(connectionString);
        return new AppDbContext(optionsBuilder.Options);
    }
}
