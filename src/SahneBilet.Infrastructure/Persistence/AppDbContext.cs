using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SahneBilet.Domain.Entities;
using SahneBilet.Infrastructure.Identity;

namespace SahneBilet.Infrastructure.Persistence;

/// <summary>
/// SahneBilet EF Core Code-First veritabanı bağlamı.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<City> Cities => Set<City>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<TripSeat> TripSeats => Set<TripSeat>();
    public DbSet<TicketOrder> TicketOrders => Set<TicketOrder>();
    public DbSet<TicketItem> TicketItems => Set<TicketItem>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
