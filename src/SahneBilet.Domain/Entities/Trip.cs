using SahneBilet.Domain.Common;
using SahneBilet.Domain.Enums;

namespace SahneBilet.Domain.Entities;

/// <summary>
/// Belirli bir firma, rota, saat ve fiyat tarifesiyle tanımlanan ulaşım seferi.
/// </summary>
public class Trip : BaseEntity
{
    public string TripCode { get; set; } = string.Empty;
    public TransportMode TransportMode { get; set; }
    public int CompanyId { get; set; }
    public int OriginCityId { get; set; }
    public int DestinationCityId { get; set; }
    public string DepartureTerminal { get; set; } = string.Empty;
    public string ArrivalTerminal { get; set; } = string.Empty;
    public DateTime DepartureTimeUtc { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }
    public decimal BasePrice { get; set; }
    public decimal BusinessSurcharge { get; set; }
    public SeatLayoutType SeatLayoutType { get; set; }
    public int TotalSeats { get; set; }
    public int AvailableSeats { get; set; }
    public bool IsActive { get; set; } = true;

    public Company? Company { get; set; }
    public City? OriginCity { get; set; }
    public City? DestinationCity { get; set; }
    public ICollection<TripSeat> Seats { get; set; } = new List<TripSeat>();
    public ICollection<TicketItem> TicketItems { get; set; } = new List<TicketItem>();
}
