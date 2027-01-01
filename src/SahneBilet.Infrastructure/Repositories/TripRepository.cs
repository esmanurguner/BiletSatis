using Microsoft.EntityFrameworkCore;
using SahneBilet.Application.Interfaces.Repositories;
using SahneBilet.Domain.Entities;
using SahneBilet.Domain.Enums;
using SahneBilet.Infrastructure.Persistence;

namespace SahneBilet.Infrastructure.Repositories;

public sealed class TripRepository : Repository<Trip>, ITripRepository
{
    public TripRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Trip>> SearchAsync(
        TransportMode? transportMode,
        int? originCityId,
        int? destinationCityId,
        DateTime? departureStartUtc,
        DateTime? departureEndUtc,
        int? companyId,
        bool onlyActiveAndUpcoming,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        var query = Context.Trips
            .AsNoTracking()
            .Include(t => t.Company)
            .Include(t => t.OriginCity)
            .Include(t => t.DestinationCity)
            .AsQueryable();

        if (onlyActiveAndUpcoming)
        {
            query = query.Where(t => t.IsActive && t.DepartureTimeUtc > utcNow && t.Company != null && t.Company.IsActive);
        }

        if (transportMode.HasValue)
        {
            query = query.Where(t => t.TransportMode == transportMode.Value);
        }

        if (originCityId.HasValue)
        {
            query = query.Where(t => t.OriginCityId == originCityId.Value);
        }

        if (destinationCityId.HasValue)
        {
            query = query.Where(t => t.DestinationCityId == destinationCityId.Value);
        }

        if (departureStartUtc.HasValue && departureEndUtc.HasValue)
        {
            query = query.Where(t => t.DepartureTimeUtc >= departureStartUtc.Value
                                     && t.DepartureTimeUtc < departureEndUtc.Value);
        }

        if (companyId.HasValue)
        {
            query = query.Where(t => t.CompanyId == companyId.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<Trip?> GetWithSeatsAsync(int tripId, CancellationToken cancellationToken = default) =>
        await Context.Trips
            .Include(t => t.Company)
            .Include(t => t.OriginCity)
            .Include(t => t.DestinationCity)
            .Include(t => t.Seats)
            .FirstOrDefaultAsync(t => t.Id == tripId, cancellationToken);

    public async Task<IReadOnlyList<Trip>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) =>
        await Context.Trips
            .AsNoTracking()
            .Include(t => t.Company)
            .Include(t => t.OriginCity)
            .Include(t => t.DestinationCity)
            .ToListAsync(cancellationToken);

    public async Task<bool> HasOrdersAsync(int tripId, CancellationToken cancellationToken = default) =>
        await Context.TicketItems.AnyAsync(i => i.TripId == tripId, cancellationToken);
}
