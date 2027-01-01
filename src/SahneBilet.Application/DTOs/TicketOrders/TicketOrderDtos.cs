using SahneBilet.Domain.Enums;

namespace SahneBilet.Application.DTOs.TicketOrders;

public sealed class SeatSelectionRequestDto
{
    public string SeatNumber { get; set; } = string.Empty;
    public string PassengerName { get; set; } = string.Empty;
}

public sealed class PurchaseTicketRequestDto
{
    public TripType TripType { get; set; } = TripType.OneWay;
    public int OutboundTripId { get; set; }
    public List<SeatSelectionRequestDto> OutboundSeats { get; set; } = new();
    public int? ReturnTripId { get; set; }
    public List<SeatSelectionRequestDto>? ReturnSeats { get; set; }
    public string ContactEmail { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
}

public sealed class TicketItemResponseDto
{
    public int Id { get; set; }
    public int TripId { get; set; }
    public string TripCode { get; set; } = string.Empty;
    public string TransportModeName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string OriginCityName { get; set; } = string.Empty;
    public string DestinationCityName { get; set; } = string.Empty;
    public string DepartureTerminal { get; set; } = string.Empty;
    public string ArrivalTerminal { get; set; } = string.Empty;
    public DateTime DepartureTimeUtc { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }
    public JourneyDirection Direction { get; set; }
    public string DirectionName { get; set; } = string.Empty;
    public string SeatNumber { get; set; } = string.Empty;
    public SeatClass SeatClass { get; set; }
    public string SeatClassName { get; set; } = string.Empty;
    public string PassengerName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
}

public sealed class TicketOrderResponseDto
{
    public int Id { get; set; }
    public string PnrCode { get; set; } = string.Empty;
    public TripType TripType { get; set; }
    public string TripTypeName { get; set; } = string.Empty;
    public DateTime OrderDateUtc { get; set; }
    public decimal TotalAmount { get; set; }
    public OrderStatus Status { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public DateTime? CancelledAtUtc { get; set; }
    public string ContactEmail { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public IReadOnlyList<TicketItemResponseDto> Items { get; set; } = Array.Empty<TicketItemResponseDto>();
}
