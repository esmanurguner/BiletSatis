using SahneBilet.Domain.Common;
using SahneBilet.Domain.Enums;

namespace SahneBilet.Domain.Entities;

/// <summary>
/// Kullanıcıya ait PNR kodlu bilet siparişi.
/// </summary>
public class TicketOrder : BaseEntity
{
    public string PnrCode { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public TripType TripType { get; set; }
    public DateTime OrderDateUtc { get; set; }
    public decimal TotalAmount { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Confirmed;
    public DateTime? CancelledAtUtc { get; set; }
    public string ContactEmail { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;

    public ICollection<TicketItem> TicketItems { get; set; } = new List<TicketItem>();
}
