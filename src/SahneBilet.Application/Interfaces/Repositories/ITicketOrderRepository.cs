using SahneBilet.Domain.Entities;

namespace SahneBilet.Application.Interfaces.Repositories;

/// <summary>
/// Bilet siparişleri ve PNR sorguları için özelleştirilmiş repository sözleşmesi.
/// </summary>
public interface ITicketOrderRepository : IRepository<TicketOrder>
{
    Task<IReadOnlyList<TicketOrder>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TicketOrder>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default);
    Task<TicketOrder?> GetByIdWithDetailsAsync(int orderId, CancellationToken cancellationToken = default);
    Task<bool> PnrExistsAsync(string pnrCode, CancellationToken cancellationToken = default);
}
