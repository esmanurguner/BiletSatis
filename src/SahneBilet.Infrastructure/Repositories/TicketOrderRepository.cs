using Microsoft.EntityFrameworkCore;
using SahneBilet.Application.Interfaces.Repositories;
using SahneBilet.Domain.Entities;
using SahneBilet.Infrastructure.Persistence;

namespace SahneBilet.Infrastructure.Repositories;

public sealed class TicketOrderRepository : Repository<TicketOrder>, ITicketOrderRepository
{
    public TicketOrderRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<TicketOrder>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default) =>
        await Context.TicketOrders
            .AsNoTracking()
            .Include(o => o.TicketItems)
                .ThenInclude(i => i.Trip!)
                    .ThenInclude(t => t.Company)
            .Include(o => o.TicketItems)
                .ThenInclude(i => i.Trip!)
                    .ThenInclude(t => t.OriginCity)
            .Include(o => o.TicketItems)
                .ThenInclude(i => i.Trip!)
                    .ThenInclude(t => t.DestinationCity)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.OrderDateUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TicketOrder>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) =>
        await Context.TicketOrders
            .AsNoTracking()
            .Include(o => o.TicketItems)
                .ThenInclude(i => i.Trip!)
                    .ThenInclude(t => t.Company)
            .Include(o => o.TicketItems)
                .ThenInclude(i => i.Trip!)
                    .ThenInclude(t => t.OriginCity)
            .Include(o => o.TicketItems)
                .ThenInclude(i => i.Trip!)
                    .ThenInclude(t => t.DestinationCity)
            .OrderByDescending(o => o.OrderDateUtc)
            .ToListAsync(cancellationToken);

    public async Task<TicketOrder?> GetByIdWithDetailsAsync(int orderId, CancellationToken cancellationToken = default) =>
        await Context.TicketOrders
            .Include(o => o.TicketItems)
                .ThenInclude(i => i.Trip!)
                    .ThenInclude(t => t.Company)
            .Include(o => o.TicketItems)
                .ThenInclude(i => i.Trip!)
                    .ThenInclude(t => t.OriginCity)
            .Include(o => o.TicketItems)
                .ThenInclude(i => i.Trip!)
                    .ThenInclude(t => t.DestinationCity)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

    public async Task<bool> PnrExistsAsync(string pnrCode, CancellationToken cancellationToken = default) =>
        await Context.TicketOrders.AnyAsync(o => o.PnrCode == pnrCode, cancellationToken);
}
