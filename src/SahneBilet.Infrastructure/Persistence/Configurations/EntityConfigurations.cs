using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SahneBilet.Domain.Entities;
using SahneBilet.Infrastructure.Identity;

namespace SahneBilet.Infrastructure.Persistence.Configurations;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(u => u.FullName).HasMaxLength(120).IsRequired();
    }
}

public sealed class CityConfiguration : IEntityTypeConfiguration<City>
{
    public void Configure(EntityTypeBuilder<City> builder)
    {
        builder.ToTable("Cities");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Code).HasMaxLength(10).IsRequired();

        builder.HasIndex(c => c.Name).IsUnique();
        builder.HasIndex(c => c.Code).IsUnique();
    }
}

public sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("Companies");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).HasMaxLength(120).IsRequired();
        builder.Property(c => c.BrandColor).HasMaxLength(20).IsRequired();
        builder.Property(c => c.DefaultCabinNote).HasMaxLength(200).IsRequired();

        builder.HasIndex(c => new { c.Name, c.TransportMode }).IsUnique();
    }
}

public sealed class TripConfiguration : IEntityTypeConfiguration<Trip>
{
    public void Configure(EntityTypeBuilder<Trip> builder)
    {
        builder.ToTable("Trips");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TripCode).HasMaxLength(30).IsRequired();
        builder.Property(t => t.DepartureTerminal).HasMaxLength(120).IsRequired();
        builder.Property(t => t.ArrivalTerminal).HasMaxLength(120).IsRequired();
        builder.Property(t => t.BasePrice).HasColumnType("decimal(18,2)");
        builder.Property(t => t.BusinessSurcharge).HasColumnType("decimal(18,2)");
        builder.Property(t => t.AvailableSeats).IsConcurrencyToken();

        builder.HasOne(t => t.Company)
            .WithMany(c => c.Trips)
            .HasForeignKey(t => t.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.OriginCity)
            .WithMany(c => c.DepartingTrips)
            .HasForeignKey(t => t.OriginCityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.DestinationCity)
            .WithMany(c => c.ArrivingTrips)
            .HasForeignKey(t => t.DestinationCityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(t => t.DepartureTimeUtc);
        builder.HasIndex(t => new { t.OriginCityId, t.DestinationCityId, t.DepartureTimeUtc });
        builder.HasIndex(t => t.CompanyId);
    }
}

public sealed class TripSeatConfiguration : IEntityTypeConfiguration<TripSeat>
{
    public void Configure(EntityTypeBuilder<TripSeat> builder)
    {
        builder.ToTable("TripSeats");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.SeatNumber).HasMaxLength(10).IsRequired();
        builder.Property(s => s.IsBooked).IsConcurrencyToken();

        builder.HasOne(s => s.Trip)
            .WithMany(t => t.Seats)
            .HasForeignKey(s => s.TripId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(s => new { s.TripId, s.SeatNumber }).IsUnique();
    }
}

public sealed class TicketOrderConfiguration : IEntityTypeConfiguration<TicketOrder>
{
    public void Configure(EntityTypeBuilder<TicketOrder> builder)
    {
        builder.ToTable("TicketOrders");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.PnrCode).HasMaxLength(12).IsRequired();
        builder.Property(o => o.UserId).HasMaxLength(450).IsRequired();
        builder.Property(o => o.TotalAmount).HasColumnType("decimal(18,2)");
        builder.Property(o => o.ContactEmail).HasMaxLength(150).IsRequired();
        builder.Property(o => o.ContactPhone).HasMaxLength(30).IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(o => o.PnrCode).IsUnique();
        builder.HasIndex(o => o.UserId);
    }
}

public sealed class TicketItemConfiguration : IEntityTypeConfiguration<TicketItem>
{
    public void Configure(EntityTypeBuilder<TicketItem> builder)
    {
        builder.ToTable("TicketItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.SeatNumber).HasMaxLength(10).IsRequired();
        builder.Property(i => i.PassengerName).HasMaxLength(120).IsRequired();
        builder.Property(i => i.UnitPrice).HasColumnType("decimal(18,2)");

        builder.HasOne(i => i.TicketOrder)
            .WithMany(o => o.TicketItems)
            .HasForeignKey(i => i.TicketOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.Trip)
            .WithMany(t => t.TicketItems)
            .HasForeignKey(i => i.TripId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.TripSeat)
            .WithMany()
            .HasForeignKey(i => i.TripSeatId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
