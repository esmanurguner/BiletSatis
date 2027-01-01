using SahneBilet.Application.DTOs.TicketOrders;

namespace SahneBilet.Application.Interfaces.Services;

public interface ITicketOrderService
{
    Task<TicketOrderResponseDto> PurchaseTicketAsync(string userId, PurchaseTicketRequestDto request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TicketOrderResponseDto>> GetMyOrdersAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TicketOrderResponseDto>> GetAllOrdersAsync(CancellationToken cancellationToken = default);
    Task<TicketOrderResponseDto> GetByIdAsync(int orderId, string requesterUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<TicketOrderResponseDto> CancelOrderAsync(int orderId, string requesterUserId, bool isAdmin, CancellationToken cancellationToken = default);
}
