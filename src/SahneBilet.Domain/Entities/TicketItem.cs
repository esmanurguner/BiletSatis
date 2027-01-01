using SahneBilet.Domain.Common;
using SahneBilet.Domain.Enums;

namespace SahneBilet.Domain.Entities;

/// <summary>
/// Sipariş içindeki tek bir yolcu ve koltuk bileti kalemi.
/// </summary>
public class TicketItem : BaseEntity
{
    public int TicketOrderId { get; set; }
    public int TripId { get; set; }
    public int TripSeatId { get; set; }
    public JourneyDirection Direction { get; set; }
    public string SeatNumber { get; set; } = string.Empty;
    public SeatClass SeatClass { get; set; }
    public string PassengerName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }

    public TicketOrder? TicketOrder { get; set; }
    public Trip? Trip { get; set; }
    public TripSeat? TripSeat { get; set; }
}
